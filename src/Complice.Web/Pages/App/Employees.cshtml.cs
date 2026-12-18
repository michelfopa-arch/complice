using Complice.Core.Auth;
using Complice.Core.Employees;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>The business's employees: add, archive when they leave, restore.</summary>
public class EmployeesModel(EmployeeData employees, Complice.Core.Billing.BillingData billing, IStringLocalizer<SharedResource> t,
    Complice.Core.Tenants.BusinessData business, Complice.Core.Email.OutboxSignal outbox, Complice.Web.Signing.SigningRequests signingRequests) : PageModel
{
    [BindProperty] public string? FullName { get; set; }
    [BindProperty] public string? Email { get; set; }
    [BindProperty] public string? JobTitle { get; set; }
    [BindProperty] public string? Language { get; set; } = "en";
    [BindProperty] public DateOnly? StartedOn { get; set; }
    [BindProperty(SupportsGet = true)] public bool ShowArchived { get; set; }
    /// <summary>Quality round 3: "Add and send to sign" on the adopted policy (the first person): with an email address,
    /// their link is emailed at once and "Signatures by person" says so; one screen and one click less.</summary>
    [BindProperty] public bool SendNow { get; set; }
    /// <summary>When the form was shown (UTC ticks), for the send's double-click guard.</summary>
    [BindProperty] public long? ShownTicks { get; set; }

    public IReadOnlyList<Employee> Employees { get; private set; } = [];
    /// <summary>Who has anything to sign, for "Send all unsigned policies" (roadmap #87). Empty on the free plan.</summary>
    public SendAllSummary SendAll { get; private set; } = new(0, 0);
    public string? Message { get; private set; }
    /// <summary>The person just added (QT-04): the list says so, with a link to their page, and the form is ready for the next one.</summary>
    public (int Id, string Name, bool IsNewHire, bool HasEmail)? JustAdded { get; private set; }
    /// <summary>Quality loop round 2 (UI): the person just added has an email address and policies to sign, so the
    /// message's "Send for signature" emails them their link at once (no second page to confirm on).</summary>
    public bool JustAddedCanSend { get; private set; }
    /// <summary>Timed test 2026-12-18 (QT18-01): who the message's "Send for signature" emails: the person just added and
    /// everyone else with an address who is still waiting (not emailed in the last 24 hours, unless something new is to
    /// sign). It used to email the last person added only, and the others got nothing without a word.</summary>
    public IReadOnlyList<Complice.Core.Employees.PersonToSign> SendFromMessage { get; private set; } = [];
    /// <summary>When this page was shown, for the send's double-click guard (as on "Signatures by person").</summary>
    public long NowTicks { get; } = DateTime.UtcNow.Ticks;
    public string Culture => Cultures.Current(HttpContext);

    private const string AddedIdKey = "EmployeeAddedId";
    private const string AddedNameKey = "EmployeeAddedName";
    private const string AddedNewHireKey = "EmployeeAddedNewHire";
    private const string AddedEmailKey = "EmployeeAddedEmail";

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        Language = Culture;
        // QA2-001: the first day is left empty and asked for. Today would make someone on staff for years a late new hire.
        StartedOn = null;
        Employees = await employees.ListAsync(tenantId, ShowArchived, cancellationToken);
        if (TempData[AddedIdKey] is int addedId && TempData[AddedNameKey] is string addedName)
            JustAdded = (addedId, addedName, TempData[AddedNewHireKey] is true, TempData[AddedEmailKey] is true);
        Message = TempData[EmployeeImportModel.MessageKey] as string;
        if ((await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures == true)
        {
            var people = await employees.PeopleToSignAsync(tenantId, cancellationToken);
            SendAll = SendAllSummary.Of(people);
            JustAddedCanSend = JustAdded is { HasEmail: true } added && people.Any(p => p.EmployeeId == added.Id && p.Email is not null);
            if (JustAddedCanSend) SendFromMessage = PersonToSign.StillWaiting(people, JustAdded!.Value.Id, DateTime.UtcNow, SignaturesModel.RecentHours);
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });

        // Simplify review 2026-12-16 (change 2): no "already working here / new hire" question. The first day decides, as
        // NewHireData.IsNewHire does: a day still to come, or within the last 30 days, is a new hire. No date: not a new hire.
        var isNewHire = StartedOn is { } firstDay && firstDay >= OntarioClock.Today.AddDays(-NewHireData.NewHireWindowDays);
        var result = await EmployeeForm.SaveAsync(this, employees, t, tenantId, null, FullName, Email, JobTitle, Language, StartedOn, cancellationToken);
        if (result is null)
        {
            Employees = await employees.ListAsync(tenantId, ShowArchived, cancellationToken);
            return Page();
        }
        // QT-04: back to the list, which confirms and links to their page, with the form ready for the next person.
        TempData[AddedIdKey] = result.Value;
        TempData[AddedNameKey] = FullName!.Trim();
        TempData[AddedNewHireKey] = isNewHire;
        TempData[AddedEmailKey] = !string.IsNullOrWhiteSpace(Email);
        if (SendNow && !string.IsNullOrWhiteSpace(Email)
            && await SignaturesModel.EmailPeopleAsync(HttpContext, employees, business, outbox, signingRequests, new HashSet<int> { result.Value },
                Complice.Web.Signing.SigningEmailKind.Request, ShownTicks, cancellationToken) is int queued && queued > 0)
        {
            var noEmail = (await employees.PeopleToSignAsync(tenantId, cancellationToken)).Count(p => p.Email is null);
            TempData[SignaturesModel.MessageKey] = SignaturesModel.SentMessage(t, queued, noEmail);
            foreach (var key in new[] { AddedIdKey, AddedNameKey, AddedNewHireKey, AddedEmailKey }) TempData.Remove(key);   // said on the next page instead
            return RedirectToPage("/App/Signatures", new { culture = Culture });
        }
        // Nothing sent (no address, nothing to sign, or the free plan): the staff page, with its next step.
        return RedirectToPage(new { culture = Culture });
    }

    public async Task<IActionResult> OnPostArchiveAsync(int employeeId, bool archive, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        await employees.SetArchivedAsync(tenantId, employeeId, archive, cancellationToken, UserClaims.UserId(User));
        return RedirectToPage(new { culture = Culture, showArchived = ShowArchived });
    }
}

/// <summary>Validation shared by the add and edit forms. Returns the saved id, or null with model errors.</summary>
public static class EmployeeForm
{
    public static async Task<int?> SaveAsync(
        PageModel page, EmployeeData employees, IStringLocalizer<SharedResource> t, int tenantId, int? employeeId,
        string? fullName, string? email, string? jobTitle, string? language, DateOnly? startedOn, CancellationToken cancellationToken,
        bool? addedAsNewHire = null)
    {
        var name = fullName?.Trim() ?? "";
        if (name.Length == 0) page.ModelState.AddModelError("FullName", t["NameRequired"]);

        string? normalized = null;
        if (!string.IsNullOrWhiteSpace(email))
        {
            if (LoginCodes.TryNormalizeEmail(email, out var valid)) normalized = valid;
            else page.ModelState.AddModelError("Email", t["InvalidEmail"]);
        }
        if (!page.ModelState.IsValid) return null;

        var result = await employees.SaveAsync(tenantId, employeeId, name, normalized,
            jobTitle?.Trim() is { Length: > 0 } title ? title[..Math.Min(title.Length, 100)] : null,
            language is "en" or "fr" ? language : "en", startedOn, cancellationToken, addedAsNewHire,
            // LR3-02: a double click on "Add" adds the person once, and the second click is answered as the first.
            doubleClickSeconds: employeeId is null ? SignaturesModel.DoubleClickSeconds : null);
        switch (result.Status)
        {
            case SaveEmployeeStatus.Saved:
                return result.EmployeeId;
            case SaveEmployeeStatus.EmailTaken:
                page.ModelState.AddModelError("Email", t["EmailTaken"]);
                return null;
            case SaveEmployeeStatus.InvalidDate:
                page.ModelState.AddModelError("StartedOn", t["StartedOnInvalid"]);
                return null;
            default:
                page.ModelState.AddModelError("FullName", t["NameRequired"]);
                return null;
        }
    }
}
