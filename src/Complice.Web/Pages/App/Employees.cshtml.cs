using Complice.Core.Auth;
using Complice.Core.Employees;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>The business's employees: add, archive when they leave, restore.</summary>
public class EmployeesModel(EmployeeData employees, Complice.Core.Billing.BillingData billing, IStringLocalizer<SharedResource> t) : PageModel
{
    [BindProperty] public string? FullName { get; set; }
    [BindProperty] public string? Email { get; set; }
    [BindProperty] public string? JobTitle { get; set; }
    [BindProperty] public string? Language { get; set; } = "en";
    [BindProperty] public DateOnly? StartedOn { get; set; }
    /// <summary>
    /// Roadmap #87: "existing" (already working here: never a new hire, the date is optional and may be approximate) or
    /// "new" (a new hire: the first day is required).
    /// </summary>
    [BindProperty] public string? Hire { get; set; }
    [BindProperty(SupportsGet = true)] public bool ShowArchived { get; set; }

    public IReadOnlyList<Employee> Employees { get; private set; } = [];
    /// <summary>Who has anything to sign, for "Send all unsigned policies" (roadmap #87). Empty on the free plan.</summary>
    public SendAllSummary SendAll { get; private set; } = new(0, 0);
    public string? Message { get; private set; }
    /// <summary>The person just added (QT-04): the list says so, with a link to their page, and the form is ready for the next one.</summary>
    public (int Id, string Name, bool IsNewHire, bool HasEmail)? JustAdded { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    private const string AddedIdKey = "EmployeeAddedId";
    private const string AddedNameKey = "EmployeeAddedName";
    private const string AddedNewHireKey = "EmployeeAddedNewHire";
    private const string AddedEmailKey = "EmployeeAddedEmail";
    private const string LastHireKey = "EmployeeLastHire";

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        Language = Culture;
        // QA2-001: the first day is left empty and asked for. Today would make someone on staff for years a late new hire.
        StartedOn = null;
        Employees = await employees.ListAsync(tenantId, ShowArchived, cancellationToken);
        // QT-01: the choice made for the person just added stays for the next one. NH-10: on a first visit neither is
        // chosen (defaulting to "already working here" made every new hire a change); a first day in the future picks
        // "a new hire" (page.js, and on the server when the form comes without a choice).
        Hire = TempData[LastHireKey] as string is ("new" or "existing") and var last ? last : null;
        if (TempData[AddedIdKey] is int addedId && TempData[AddedNameKey] is string addedName)
            JustAdded = (addedId, addedName, TempData[AddedNewHireKey] is true, TempData[AddedEmailKey] is true);
        Message = TempData[EmployeeImportModel.MessageKey] as string;
        if ((await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures == true)
            SendAll = SendAllSummary.Of(await employees.PeopleToSignAsync(tenantId, cancellationToken));
        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });

        if (string.IsNullOrEmpty(Hire) && StartedOn > OntarioClock.Today) Hire = "new";   // NH-10: a first day still to come is a new hire
        if (Hire is not ("existing" or "new")) ModelState.AddModelError(nameof(Hire), t["HireKindRequired"]);
        var isNewHire = Hire == "new";
        var result = await EmployeeForm.SaveAsync(this, employees, t, tenantId, null, FullName, Email, JobTitle, Language, StartedOn, cancellationToken,
            requireStartedOn: isNewHire, addedAsNewHire: isNewHire);
        if (result is null)
        {
            Employees = await employees.ListAsync(tenantId, ShowArchived, cancellationToken);
            return Page();
        }
        // QT-04: back to the list, which confirms and links to their page (where a new hire's pack is sent), with the
        // form ready for the next person and the same choice of "already working here / new hire".
        TempData[AddedIdKey] = result.Value;
        TempData[AddedNameKey] = FullName!.Trim();
        TempData[AddedNewHireKey] = isNewHire;
        TempData[AddedEmailKey] = !string.IsNullOrWhiteSpace(Email);
        TempData[LastHireKey] = Hire;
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
        bool requireStartedOn = false, bool? addedAsNewHire = null)
    {
        var name = fullName?.Trim() ?? "";
        if (name.Length == 0) page.ModelState.AddModelError("FullName", t["NameRequired"]);
        // Adding someone asks for their first day (QA2-001): it decides whether they are a new hire (the 30-day rule).
        // Editing does not, so a person imported without a date can still be saved.
        if (requireStartedOn && startedOn is null) page.ModelState.AddModelError("StartedOn", t["StartedOnRequired"]);

        string? normalized = null;
        if (!string.IsNullOrWhiteSpace(email))
        {
            if (LoginCodes.TryNormalizeEmail(email, out var valid)) normalized = valid;
            else page.ModelState.AddModelError("Email", t["InvalidEmail"]);
        }
        if (!page.ModelState.IsValid) return null;

        var result = await employees.SaveAsync(tenantId, employeeId, name, normalized,
            jobTitle?.Trim() is { Length: > 0 } title ? title[..Math.Min(title.Length, 100)] : null,
            language is "en" or "fr" ? language : "en", startedOn, cancellationToken, addedAsNewHire);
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
