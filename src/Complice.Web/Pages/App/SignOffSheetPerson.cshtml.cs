using Complice.Core.Employees;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.App;

/// <summary>
/// One person's policies and their combined sign-off sheet, to print (roadmap #87, slice F): the text of every policy
/// they have to sign, in the page's language, then one sheet with a line per policy (title, version, adoption date,
/// the first characters of the text's fingerprint, a box for initials), the statement and one signature line.
/// The owner then records the signed sheet once on "Signatures by person".
/// </summary>
public class SignOffSheetPersonModel(
    BusinessData business, EmployeeData employees, SigningRequests signingRequests, Complice.Core.Storage.IFileStore files) : PageModel
{
    [BindProperty(SupportsGet = true)] public int EmployeeId { get; set; }

    public PersonToSign? Person { get; private set; }
    public IReadOnlyList<SheetPolicy> Policies { get; private set; } = [];
    public string LegalName { get; private set; } = "";
    public string? LogoDataUrl { get; private set; }
    public string Culture => Cultures.Current(HttpContext);
    /// <summary>The other language, offered when the person reads it instead.</summary>
    public string OtherCulture => Culture == "fr" ? "en" : "fr";

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null) return NotFound();
        Person = (await employees.PeopleToSignAsync(tenantId, cancellationToken)).FirstOrDefault(p => p.EmployeeId == EmployeeId);
        // Nothing left to sign (or not this business's employee): back to the list, which says where things stand.
        if (Person is null) return RedirectToPage("/App/Signatures", new { culture = Culture });

        Policies = await signingRequests.SheetPoliciesAsync(tenantId, profile.JurisdictionCode,
            Person.Policies.Select(p => p.AdoptedPolicyId).ToHashSet(), cancellationToken);
        LegalName = profile.LegalName;
        LogoDataUrl = await Complice.Core.Storage.LogoFile.DataUrlAsync(files, profile.LogoFileKey, profile.LogoContentType, cancellationToken);
        return Page();
    }
}
