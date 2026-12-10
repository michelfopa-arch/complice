using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.App;

/// <summary>The policy in force, rebuilt from its immutable template version and the saved answers. Printable.</summary>
public class PolicyDocumentModel(PolicyData policies, BusinessData business) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Code { get; set; } = "";

    public AdoptedPolicy? Adopted { get; private set; }
    public TemplateVersion? Version { get; private set; }
    public bool IsOutdated { get; private set; }
    public bool JustAdopted { get; private set; }
    public IReadOnlyList<DocumentBlock> Document { get; private set; } = [];
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null) return NotFound();

        Adopted = await policies.GetLatestAdoptionAsync(tenantId, Code, cancellationToken);
        if (Adopted is null) return RedirectToPage("/App/Policy", new { culture = Culture, code = Code });

        Version = await policies.GetVersionAsync(profile.JurisdictionCode, Code, Adopted.TemplateVersionId, cancellationToken);
        var current = await policies.GetVersionAsync(profile.JurisdictionCode, Code, cancellationToken: cancellationToken);
        if (Version is null) return NotFound();
        IsOutdated = current is not null && current.TemplateVersionId != Version.TemplateVersionId;

        var values = Adopted.Values;
        values.TryAdd(TemplateRenderer.BusinessNameField, Adopted.LegalName);
        values[TemplateRenderer.AdoptedOnField] = Adopted.AdoptedOn.ToLongText();
        Document = TemplateRenderer.Render(Version.Body(Culture), values, field => $"[{field}]");

        JustAdopted = TempData[PolicyModel.AdoptedKey] is true;
        return Page();
    }
}
