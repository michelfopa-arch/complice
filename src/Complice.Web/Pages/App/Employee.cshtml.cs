using Complice.Core.Employees;
using Complice.Core.Tenants;
using Complice.Core.Training;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>Change an employee's name, email, job title or language.</summary>
public class EmployeeModel(EmployeeData employees, BusinessData business, TrainingData training, IStringLocalizer<SharedResource> t) : PageModel
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    [BindProperty] public string? FullName { get; set; }
    [BindProperty] public string? Email { get; set; }
    [BindProperty] public string? JobTitle { get; set; }
    [BindProperty] public string? Language { get; set; } = "en";
    public IReadOnlyList<TrainingRecord> Training { get; private set; } = [];
    public IReadOnlyDictionary<string, string> CourseTitles { get; private set; } = new Dictionary<string, string>();
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var employee = (await employees.ListAsync(tenantId, includeArchived: true, cancellationToken)).FirstOrDefault(e => e.EmployeeId == Id);
        if (employee is null) return NotFound();

        (FullName, Email, JobTitle, Language) = (employee.FullName, employee.Email, employee.JobTitle, employee.PreferredCulture);
        await LoadTrainingAsync(tenantId, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var saved = await EmployeeForm.SaveAsync(this, employees, t, tenantId, Id, FullName, Email, JobTitle, Language, cancellationToken);
        if (saved is null)
        {
            await LoadTrainingAsync(tenantId, cancellationToken);
            return Page();
        }
        return RedirectToPage("/App/Employees", new { culture = Culture });
    }

    private async Task LoadTrainingAsync(int tenantId, CancellationToken cancellationToken)
    {
        Training = await training.RecordsAsync(tenantId, Id, cancellationToken);
        if (Training.Count == 0 || await business.GetAsync(tenantId, cancellationToken) is not { } profile) return;
        CourseTitles = (await training.CoursesAsync(profile.JurisdictionCode, cancellationToken))
            .ToDictionary(c => c.TrainingCode, c => c.Title(Culture));
    }
}
