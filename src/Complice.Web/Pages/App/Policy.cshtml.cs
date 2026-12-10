using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>Fill in a template, preview it in the page's language, and adopt it (AD-6, AD-7).</summary>
public class PolicyModel(PolicyData policies, BusinessData business, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string AdoptedKey = "PolicyAdopted";

    [BindProperty(SupportsGet = true)] public string Code { get; set; } = "";
    [BindProperty] public Dictionary<string, string?> Values { get; set; } = new();
    [BindProperty] public DateOnly? AdoptedOn { get; set; }

    public TemplateVersion? Template { get; private set; }
    public AdoptedPolicy? Latest { get; private set; }
    public IReadOnlyList<DocumentBlock> Preview { get; private set; } = [];
    public DateOnly Today => OntarioClock.Today;
    public string Culture => Cultures.Current(HttpContext);

    private BusinessProfile? _business;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;

        var previous = Latest?.Values ?? [];
        Values = Template!.Fields.ToDictionary(f => f.FieldCode, f => previous.GetValueOrDefault(f.FieldCode) ?? f.DefaultValue);
        AdoptedOn = Today;
        BuildPreview();
        return Page();
    }

    public async Task<IActionResult> OnPostPreviewAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        ModelState.Clear();
        BuildPreview();
        return Page();
    }

    public async Task<IActionResult> OnPostAdoptAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;

        var values = new Dictionary<string, string>();
        foreach (var field in Template!.Fields)
        {
            var value = PolicyValues.Clean(Values.GetValueOrDefault(field.FieldCode), field.MaxLength);
            if (field.IsRequired && value.Length == 0) ModelState.AddModelError($"Values[{field.FieldCode}]", t["FieldRequired"]);
            values[field.FieldCode] = value;
        }
        if (AdoptedOn is null) ModelState.AddModelError(nameof(AdoptedOn), t["DateRequired"]);
        else if (AdoptedOn > Today) ModelState.AddModelError(nameof(AdoptedOn), t["DateInFuture"]);
        else values[TemplateRenderer.PreparedOnField] = PolicyValues.PreparedOn(Latest, AdoptedOn.Value);

        BuildPreview();
        if (!ModelState.IsValid) return Page();

        // The business name at adoption time is part of the adopted text.
        values[TemplateRenderer.BusinessNameField] = _business!.LegalName;

        var result = await policies.AdoptAsync(
            UserClaims.TenantId(User)!.Value, UserClaims.UserId(User), Template.TemplateVersionId, values, AdoptedOn!.Value, cancellationToken);
        switch (result.Status)
        {
            case AdoptStatus.Adopted:
                TempData[AdoptedKey] = true;
                return RedirectToPage("/App/PolicyDocument", new { culture = Culture, code = Code });
            case AdoptStatus.InvalidDate:
                ModelState.AddModelError(nameof(AdoptedOn), t["DateInFuture"]);
                return Page();
            case AdoptStatus.NotCurrent:
                return RedirectToPage(new { culture = Culture, code = Code });
            case AdoptStatus.PlanRequired:
                TempData[BillingModel.MessageKey] = t["PlanRequiredPolicy"].Value;
                return RedirectToPage("/App/Billing", new { culture = Culture });
            default:
                ModelState.AddModelError("", t["FieldRequired"]);
                return Page();
        }
    }

    private void BuildPreview()
    {
        var values = new Dictionary<string, string?>(Values)
        {
            [TemplateRenderer.BusinessNameField] = _business!.LegalName,
            [TemplateRenderer.AdoptedOnField] = AdoptedOn?.ToLongText(),
        };
        if (AdoptedOn is { } on && DateOnly.TryParseExact(PolicyValues.PreparedOn(Latest, on), "yyyy-MM-dd", out var preparedOn))
            values[TemplateRenderer.PreparedOnField] = preparedOn.ToLongText();
        var labels = Template!.Fields.ToDictionary(f => f.FieldCode, f => f.Label(Culture));
        Preview = TemplateRenderer.Render(Template.Body(Culture), values,
            field => $"[{labels.GetValueOrDefault(field) ?? t["AdoptedOnLabel"]}]");
    }

    /// <summary>Loads the business, the current template version and the latest adoption. Returns a result to stop with, if any.</summary>
    private async Task<IActionResult?> LoadAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });

        _business = await business.GetAsync(tenantId, cancellationToken);
        if (_business is null) return NotFound();

        Template = await policies.GetVersionAsync(_business.JurisdictionCode, Code, cancellationToken: cancellationToken);
        if (Template is null) return NotFound();

        Latest = await policies.GetLatestAdoptionAsync(tenantId, Code, cancellationToken);
        return null;
    }
}
