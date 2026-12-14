using Complice.Core.Auth;
using Complice.Core.Employees;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>The business's employees: add, archive when they leave, restore.</summary>
public class EmployeesModel(EmployeeData employees, IStringLocalizer<SharedResource> t) : PageModel
{
    [BindProperty] public string? FullName { get; set; }
    [BindProperty] public string? Email { get; set; }
    [BindProperty] public string? JobTitle { get; set; }
    [BindProperty] public string? Language { get; set; } = "en";
    [BindProperty] public DateOnly? StartedOn { get; set; }
    [BindProperty(SupportsGet = true)] public bool ShowArchived { get; set; }

    public IReadOnlyList<Employee> Employees { get; private set; } = [];
    public string? Message { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        Language = Culture;
        // QA2-001: the first day is left empty and asked for. Today would make someone on staff for years a late new hire.
        StartedOn = null;
        Employees = await employees.ListAsync(tenantId, ShowArchived, cancellationToken);
        Message = TempData[EmployeeImportModel.MessageKey] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });

        var result = await EmployeeForm.SaveAsync(this, employees, t, tenantId, null, FullName, Email, JobTitle, Language, StartedOn, cancellationToken, requireStartedOn: true);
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
        await employees.SetArchivedAsync(tenantId, employeeId, archive, cancellationToken);
        return RedirectToPage(new { culture = Culture, showArchived = ShowArchived });
    }
}

/// <summary>Validation shared by the add and edit forms. Returns the saved id, or null with model errors.</summary>
public static class EmployeeForm
{
    public static async Task<int?> SaveAsync(
        PageModel page, EmployeeData employees, IStringLocalizer<SharedResource> t, int tenantId, int? employeeId,
        string? fullName, string? email, string? jobTitle, string? language, DateOnly? startedOn, CancellationToken cancellationToken,
        bool requireStartedOn = false)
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
            language is "en" or "fr" ? language : "en", startedOn, cancellationToken);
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
