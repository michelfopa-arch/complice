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
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        Language = Culture;
        // QA2-001: the first day is left empty and asked for. Today would make someone on staff for years a late new hire.
        StartedOn = null;
        Employees = await employees.ListAsync(tenantId, ShowArchived, cancellationToken);
        // Roadmap #87: the first people added are usually staff already working there; later ones usually new hires.
        Hire = Employees.Count == 0 ? "existing" : "new";
        Message = TempData[EmployeeImportModel.MessageKey] as string;
        if ((await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures == true)
            SendAll = SendAllSummary.Of(await employees.PeopleToSignAsync(tenantId, cancellationToken));
        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });

        if (Hire is not ("existing" or "new")) ModelState.AddModelError(nameof(Hire), t["HireKindRequired"]);
        var isNewHire = Hire == "new";
        var result = await EmployeeForm.SaveAsync(this, employees, t, tenantId, null, FullName, Email, JobTitle, Language, StartedOn, cancellationToken,
            requireStartedOn: isNewHire, addedAsNewHire: isNewHire);
        if (result is null)
        {
            Employees = await employees.ListAsync(tenantId, ShowArchived, cancellationToken);
            return Page();
        }
        // Straight to their page, where the new-hire pack is sent.
        return RedirectToPage("/App/Employee", new { culture = Culture, id = result, added = true });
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
