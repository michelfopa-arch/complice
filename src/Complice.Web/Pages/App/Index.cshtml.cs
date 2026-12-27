using System.Security.Claims;
using Complice.Core.Billing;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Posters;
using Complice.Core.Reminders;
using Complice.Core.Training;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Reminders;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>Owner dashboard: the business, its progress and its obligations. Sends a user without a business to the setup first.</summary>
public class IndexModel(
    BusinessData business, ObligationData obligations, EmployeeData employees, PolicyData policies, ReminderService reminders, BillingData billing, TrainingOverview training, PosterData posters, NewHireData newHires,
    ChecklistData checklists, Complice.Core.Complaints.ComplaintData complaints, Complice.Core.Privacy.IncidentData incidents, Complice.Core.Privacy.PrivacyRequestData privacyRequests, Complice.Core.Subcontractors.SubcontractorData subcontractors, IWebHostEnvironment environment, IStringLocalizer<SharedResource> t) : PageModel
{
    public string Email { get; private set; } = "";
    public BusinessProfile? Business { get; private set; }
    public IReadOnlyList<Obligation> Obligations { get; private set; } = [];
    public bool JustSaved { get; private set; }
    public SignatureSummary Signatures { get; private set; } = new(0, 0);
    /// <summary>How many people still have a policy to sign (QT-10).</summary>
    public int PeopleToSign { get; private set; }
    /// <summary>LR2-03: people to sign, with an email address, to whom nothing was sent yet.</summary>
    public int NothingSentYet { get; private set; }
    public PlanInfo? Plan { get; private set; }
    /// <summary>The first-run checklist (roadmap #16); shown while <see cref="Checklist.IsVisible"/>.</summary>
    public Checklist? Checklist { get; private set; }
    public TrainingSnapshot Training { get; private set; } = new([]);
    public PosterSnapshot Posters { get; private set; } = new([]);
    /// <summary>Roadmap #101: subcontractor documents expired or ending within 30 days.</summary>
    public Complice.Core.Subcontractors.SubcontractorSnapshot Subcontractors { get; private set; } = new([]);
    /// <summary>Roadmap 103 (NH-08): one line per new hire with their pack, kept until done and the first day has passed.</summary>
    public IReadOnlyList<NewHireLine> NewHires { get; private set; } = [];
    /// <summary>Adopted policies whose template has a newer version, usually after a law change.</summary>
    public IReadOnlyList<PolicySummary> OutdatedPolicies { get; private set; } = [];
    /// <summary>Roadmap item 108: own policies whose review, as the owner chose it, is due or comes within 30 days.</summary>
    public IReadOnlyList<OwnPolicySummary> OwnReviews { get; private set; } = [];
    /// <summary>How many policies are adopted (B4: the signatures tile says "no employees yet" rather than "no policy").</summary>
    public int AdoptedPolicies { get; private set; }
    /// <summary>Roadmap #87, slice H: required templates not adopted yet that the guided pass would open.</summary>
    public int PassCount { get; private set; }
    /// <summary>Open harassment complaint cases (roadmap #25); only the owner sees any.</summary>
    public IReadOnlyList<Complice.Core.Complaints.ComplaintCase> OpenComplaints { get; private set; } = [];
    /// <summary>Confidentiality incidents whose risk is not assessed or whose notifications are missing (roadmap #32).</summary>
    public int IncidentsToHandle { get; private set; }
    /// <summary>Requests about personal information not answered yet, the soonest first (roadmap #92); only the owner sees any.</summary>
    public IReadOnlyList<Complice.Core.Privacy.PrivacyRequest> OpenRequests { get; private set; } = [];
    public string Culture => Cultures.Current(HttpContext);

    public const string ReminderMessageKey = "ReminderMessage";
    public string? ReminderMessage { get; private set; }

    /// <summary>The test button only exists on a developer laptop.</summary>
    public bool CanTestReminders => environment.IsDevelopment();

    public int DoneCount => Obligations.Count(o => o.IsDone);
    public int PercentDone => Obligations.Count == 0 ? 0 : DoneCount * 100 / Obligations.Count;

    /// <summary>Obligations not done whose deadline has passed or comes within <see cref="ReminderDigest.DeadlineDays"/> days.</summary>
    public IEnumerable<Obligation> Deadlines => Obligations
        .Where(o => o.DueOn is { } due && DateOnly.FromDateTime(due) <= OntarioClock.Today.AddDays(ReminderDigest.DeadlineDays))
        .OrderBy(o => o.DueOn);

    /// <summary>The soonest review among obligations that are done and reviewed regularly.</summary>
    public Obligation? NextReview => Obligations
        .Where(o => o.IsDone && o.NextReviewOn is not null)
        .MinBy(o => o.NextReviewOn);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId)
        {
            return RedirectToPage("/App/Business", new { culture = Culture });
        }

        Business = await business.GetAsync(tenantId, cancellationToken);
        if (Business is null) return NotFound();
        Plan = await billing.GetPlanAsync(tenantId, cancellationToken);
        Checklist = await checklists.GetAsync(tenantId, cancellationToken);

        if (Business.AllEmployeesInJurisdiction)
        {
            Obligations = await obligations.ForTenantAsync(tenantId, cancellationToken: cancellationToken);
            Signatures = await employees.SummaryAsync(tenantId, cancellationToken);
            if (Signatures.Expected > Signatures.Signed)
            {
                var people = await employees.PeopleToSignAsync(tenantId, cancellationToken);
                PeopleToSign = people.Count;
                // LR2-03: people with an address who were never sent anything (adding a person emails nothing).
                NothingSentYet = people.Count(p => p.Email is not null && p.LastEmailedUtc is null && p.LastShownUtc is null && p.LastRequestedUtc is null);
            }
            var adopted = await policies.ListAsync(tenantId, cancellationToken);
            var own = await policies.ListOwnAsync(tenantId, cancellationToken);
            // Round 7: the policies in force, templates and own policies (it counted every template of the province).
            AdoptedPolicies = adopted.Count(p => p.AdoptedPolicyId is not null) + own.Count;
            OutdatedPolicies = adopted.Where(p => p.IsOutdated).ToList();
            PassCount = GuidedPass.Queue(adopted).Count;
            OwnReviews = ReminderDigest.OwnReviewsOf(own, OntarioClock.Today);
            Training = await training.ForTenantAsync(tenantId, Business.JurisdictionCode, OntarioClock.Today, cancellationToken);
            Posters = await posters.ForTenantAsync(tenantId, Business.JurisdictionCode, OntarioClock.Today, cancellationToken);
            NewHires = await newHires.LinesAsync(tenantId, Business.JurisdictionCode, Obligations.Any(o => o.ObligationCode == "new_hire_info"),
                await employees.ListAsync(tenantId, cancellationToken: cancellationToken), OntarioClock.Today, cancellationToken);
        }

        Subcontractors = await subcontractors.SnapshotAsync(tenantId, Business.JurisdictionCode, OntarioClock.Today, cancellationToken);
        OpenComplaints = (await complaints.ListAsync(tenantId, UserClaims.UserId(User), cancellationToken)).Where(c => c.IsOpen).ToList();
        if (Business.JurisdictionCode == "QC")
        {
            IncidentsToHandle = (await incidents.ListAsync(tenantId, UserClaims.UserId(User), cancellationToken)).Count(i => i.NotificationsMissing || i.RiskToAssess);
            OpenRequests = (await privacyRequests.ListAsync(tenantId, UserClaims.UserId(User), cancellationToken)).Where(r => r.IsOpen).ToList();
        }

        Email = User.FindFirstValue(ClaimTypes.Email) ?? "";
        JustSaved = TempData[BusinessModel.SavedKey] is true;
        ReminderMessage = TempData[ReminderMessageKey] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostRemindersAsync(bool enabled, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!await business.SetRemindersAsync(tenantId, enabled, cancellationToken)) return NotFound();
        TempData[ReminderMessageKey] = t[enabled ? "RemindersTurnedOn" : "RemindersTurnedOff"].Value;
        return RedirectToPage(new { culture = Culture });
    }

    public async Task<IActionResult> OnPostHideChecklistAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        await checklists.HideAsync(tenantId, cancellationToken);
        return RedirectToPage(new { culture = Culture });
    }

    /// <summary>Development only: builds and queues this business's reminder now, ignoring the weekly limit.</summary>
    public async Task<IActionResult> OnPostTestReminderAsync(CancellationToken cancellationToken)
    {
        if (!CanTestReminders) return NotFound();
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });

        var run = await reminders.RunAsync(tenantId, isTest: true, cancellationToken);
        TempData[ReminderMessageKey] = run.Outcome == ReminderOutcome.Queued
            ? t["ReminderTestQueued", run.Queued].Value
            : t["ReminderTestNothing"].Value;
        return RedirectToPage(new { culture = Culture });
    }
}
