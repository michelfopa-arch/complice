using Complice.Core.Employees;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// One person's policies and their combined sign-off sheet, to print (roadmap #87, slice F): the text of every policy
/// they have to sign, in the page's language, then one sheet with a line per policy (title, version, adoption date,
/// the first characters of the text's fingerprint, a box for initials), the statement and one signature line.
/// The owner then records the signed sheet once on "Signatures by person".
/// </summary>
public class SignOffSheetPersonModel(
    BusinessData business, EmployeeData employees, NewHireData newHires, SigningRequests signingRequests, Complice.Core.Storage.IFileStore files,
    IStringLocalizer<SharedResource> t) : PageModel
{
    [BindProperty(SupportsGet = true)] public int EmployeeId { get; set; }

    public PersonToSign? Person { get; private set; }
    public IReadOnlyList<SheetPolicy> Policies { get; private set; } = [];
    public string LegalName { get; private set; } = "";
    public string? LogoDataUrl { get; private set; }
    /// <summary>NH-03: for a new hire, the set starts with their rights: the Ontario poster PDFs (English, and French for a
    /// French set) or the CNESST page, each with its link and QR code. Empty for anyone else.</summary>
    public IReadOnlyList<(string Label, string Url, string QrDataUrl)> Rights { get; private set; } = [];
    public bool IsQuebec { get; private set; }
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
        IsQuebec = profile.JurisdictionCode == "QC";
        if ((await newHires.ListAsync(tenantId, EmployeeId, cancellationToken)).FirstOrDefault() is { } hire && NewHireData.IsNewHire(hire))
        {
            IEnumerable<(string Label, string Url)> rights = IsQuebec
                ? [(t["PackEmailRightsTextQuebec"].Value, NewHirePackEmail.QuebecRightsUrl)]
                : NewHirePackEmail.EsaPosters(Culture).Select(p => (t["PackEmailPosterPdf_" + p.Language].Value, p.Url));
            Rights = rights.Select(r => (r.Label, r.Url, "data:image/png;base64," + Convert.ToBase64String(Complice.Core.Posters.PosterPackDocument.QrPng(r.Url)))).ToList();
        }
        LogoDataUrl = await Complice.Core.Storage.LogoFile.DataUrlAsync(files, profile.LogoFileKey, profile.LogoContentType, cancellationToken);
        return Page();
    }
}
