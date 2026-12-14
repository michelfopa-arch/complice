using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.App;

/// <summary>
/// A one-page sheet to print for signing a policy on paper (QA-002): the policy's title and version, a sentence the
/// employee signs, and a line per person (name, signature, date). Lists those who have not signed, or one person
/// (<see cref="Employee"/>), with a few blank lines. The owner then records each signature on the policy page.
/// </summary>
public class SignOffSheetModel(PolicyData policies, BusinessData business, EmployeeData employees, Complice.Core.Storage.IFileStore files) : PageModel
{
    /// <summary>Blank lines printed after the names, for people not in Complice yet.</summary>
    public const int BlankLines = 4;

    [BindProperty(SupportsGet = true)] public string Code { get; set; } = "";
    [BindProperty(SupportsGet = true)] public int? Employee { get; set; }

    public AdoptedPolicy? Adopted { get; private set; }
    public TemplateVersion? Version { get; private set; }
    public string LegalName { get; private set; } = "";
    public string? LogoDataUrl { get; private set; }
    public IReadOnlyList<string> Names { get; private set; } = [];
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null) return NotFound();
        Adopted = await policies.GetLatestAdoptionAsync(tenantId, Code, cancellationToken);
        if (Adopted is null) return RedirectToPage("/App/Policies", new { culture = Culture });
        Version = await policies.VersionOfAsync(profile.JurisdictionCode, Code, Adopted, cancellationToken);
        if (Version is null) return NotFound();

        LegalName = profile.LegalName;
        LogoDataUrl = await Complice.Core.Storage.LogoFile.DataUrlAsync(files,
            profile.LogoFileKey, profile.LogoContentType, cancellationToken);
        Names = (await employees.SignaturesForPolicyAsync(tenantId, Code, cancellationToken)).Employees
            .Where(s => s.SignedUtc is null && (Employee is null || s.EmployeeId == Employee))
            .Select(s => s.FullName)
            .ToList();
        return Page();
    }
}
