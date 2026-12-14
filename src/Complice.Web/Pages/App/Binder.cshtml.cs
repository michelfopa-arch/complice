using Complice.Core.Billing;
using Complice.Core.Binder;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Posters;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Complice.Core.Training;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>The inspection binder: obligations, policies in force and their signatures, in one PDF in the page's language.</summary>
public class BinderModel(
    BusinessData business, ObligationData obligations, PolicyData policies, EmployeeData employees, BillingData billing, TrainingOverview training, PosterData posters,
    Complice.Core.Storage.IFileStore files, IStringLocalizer<SharedResource> t) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null) return NotFound();
        if (!profile.AllEmployeesInJurisdiction) return RedirectToPage("/App/Index", new { culture = Culture });
        if ((await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures != true)
        {
            TempData[BillingModel.MessageKey] = t["PlanRequiredBinder"].Value;
            return RedirectToPage("/App/Billing", new { culture = Culture });
        }

        var culture = Culture;
        var today = OntarioClock.Today;

        var rows = new List<BinderObligationRow>();
        foreach (var obligation in await obligations.ForTenantAsync(tenantId, cancellationToken: cancellationToken))
        {
            string? note = null;
            if (obligation.Status != ObligationStatus.Missing)
            {
                var latest = (await obligations.HistoryAsync(tenantId, obligation.ObligationCode, cancellationToken)).FirstOrDefault();
                note = latest is { IsDone: true } ? latest.Note : null;
            }
            rows.Add(new BinderObligationRow(
                obligation.Title(culture),
                t["Category_" + obligation.Category],
                obligation.Status,
                t["Status_" + obligation.Status],
                obligation.CompletedOn?.ToLongText(),
                obligation.NextReviewOn?.ToLongText(),
                note));
        }

        var inForce = new List<BinderPolicy>();
        foreach (var summary in await policies.InForceAsync(tenantId, cancellationToken))
        {
            var adopted = await policies.GetLatestAdoptionAsync(tenantId, summary.TemplateCode, cancellationToken);
            if (adopted is null) continue;
            var version = await policies.VersionOfAsync(profile.JurisdictionCode, summary.TemplateCode, adopted, cancellationToken);
            if (version is null) continue;

            var signatures = (await employees.SignaturesForPolicyAsync(tenantId, summary.TemplateCode, cancellationToken)).Employees
                // A signature on paper (QA-002) is never printed as an electronic one: it says who recorded it and when.
                .Select(s => s.IsOnPaper
                    // QA2-003: the recorder's name when the account has one, never the sign-in email.
                    ? new BinderSignatureRow(s.FullName, true, s.PaperRecordedBy is { } recorder
                        ? t["BinderPaperSigned", DateOnly.FromDateTime(s.PaperSignedOn!.Value).ToLongText(), recorder, OntarioClock.FromUtc(s.PaperRecordedUtc!.Value).ToLongText()]
                        : t["BinderPaperSignedNoName", DateOnly.FromDateTime(s.PaperSignedOn!.Value).ToLongText(), OntarioClock.FromUtc(s.PaperRecordedUtc!.Value).ToLongText()])
                    : s.SignedUtc is { } signed
                    ? new BinderSignatureRow(s.FullName, true, string.Join(" · ",
                        new[] { SignedText(signed), s.QuizAnswered ? t["BinderQuizAnswered"].Value : null, LinkText(s) }.OfType<string>()))
                    : new BinderSignatureRow(s.FullName, false, t["NotSigned"]))
                .ToList();

            inForce.Add(new BinderPolicy(
                version.Title(culture),
                PolicyText.AdoptedByLine(t, version, adopted),
                PolicyText.Render(version, adopted.Values, adopted.LegalName, adopted.AdoptedOn, culture),
                signatures));
        }

        var trainingSections = (await training.ForTenantAsync(tenantId, profile.JurisdictionCode, today, cancellationToken)).Courses
            .Select(c => new BinderTraining(c.Course.Title(culture), c.Rows
                .Select(r => new BinderTrainingRow(
                    r.FullName,
                    r.State is TrainingState.Valid or TrainingState.ExpiringSoon,
                    t["TrainingState_" + r.State],
                    r.Latest?.CompletedOn.ToLongText(),
                    r.Latest?.ExpiresOn?.ToLongText(),
                    r.Latest?.Provider))
                .ToList()))
            .ToList();

        var posterRows = (await posters.ForTenantAsync(tenantId, profile.JurisdictionCode, today, cancellationToken)).Rows
            .Select(r => new BinderPosterRow(
                r.Poster.Title(culture),
                r.IsPosted,
                t[r.IsPosted ? "BinderPosterUp" : r.Latest is null ? "PosterNotRecorded" : "PosterTakenDown"],
                r.IsPosted ? r.Latest!.PostedOn!.Value.ToLongText() : null,
                r.IsPosted ? r.Latest!.Location : null))
            .ToList();

        var labels = new BinderLabels
        {
            Title = t["BinderTitle"],
            PreparedOn = t["BinderPreparedOn", today.ToLongText()],
            Intro = t["BinderIntro", profile.LegalName],
            Disclaimer = t["BinderDisclaimer"],
            Obligations = t["BinderObligations"],
            ColObligation = t["BinderColObligation"],
            ColStatus = t["BinderColStatus"],
            ColCompleted = t["BinderColCompleted"],
            ColNextReview = t["BinderColNextReview"],
            ColNote = t["BinderColNote"],
            Policies = t["BinderPolicies"],
            NoPolicies = t["BinderNoPolicies"],
            Signatures = t["SignaturesTitle"],
            ColEmployee = t["BinderColEmployee"],
            ColSigned = t["BinderColSigned"],
            NoEmployees = t["BinderNoEmployees"],
            Page = t["BinderPage"],
            Of = t["BinderOf"],
            Training = t["BinderTraining"],
            ColExpires = t["TrainingExpiresLabel"],
            ColProvider = t["TrainingProviderLabel"],
            NoTrainingRows = t["TrainingNobodyYet"],
            Posters = t["PostersTitle"],
            ColPoster = t["PosterLabel"],
            ColPostedOn = t["PosterPostedOnLabel"],
            ColLocation = t["PosterLocationColumn"],
        };

        var pdf = BinderDocument.Generate(new BinderContent(profile.LegalName, profile.JurisdictionName(culture), labels, rows, inForce, trainingSections, posterRows,
            await Complice.Core.Storage.LogoFile.BytesAsync(files, profile.LogoFileKey, cancellationToken)));

        // Opens in the browser's PDF viewer; saving keeps a dated file name.
        Response.Headers.ContentDisposition = $"inline; filename=\"complice-binder-{today:yyyy-MM-dd}.pdf\"";
        Response.Headers.CacheControl = "no-store";
        return File(pdf, "application/pdf");
    }

    /// <summary>How the link behind an electronic signature reached the person (roadmap #87); null before #87.</summary>
    private string? LinkText(PolicySignature s) => s.LinkChannel switch
    {
        "email" or "reminder" or "renew" when s.LinkSentTo is { } to && s.LinkCreatedUtc is { } sent =>
            t["BinderLinkEmailed", MaskEmail(to), OntarioClock.FromUtc(sent).ToLongText()].Value,
        "shown" => s.LinkCreatedBy is { } by ? t["BinderLinkShown", by].Value : t["BinderLinkShownNoName"].Value,
        "continue" => t["BinderLinkContinued"].Value,
        _ => null,
    };

    /// <summary>"d…@example.com": the binder shows only the first letter of the address; the export has it whole.</summary>
    public static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        return at <= 0 ? "…" : $"{email[0]}…{email[at..]}";
    }

    /// <summary>The date and Toronto time of a signature: "December 10, 2026, 14:32".</summary>
    private static string SignedText(DateTime utc)
    {
        var local = OntarioClock.FromUtc(utc);
        return $"{local.ToLongText()}, {local:HH:mm}";
    }
}
