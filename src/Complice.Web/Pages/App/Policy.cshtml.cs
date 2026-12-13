using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>One blank of a policy form: its answers so far (by key) and the page's language.</summary>
public sealed record PolicyFieldInput(TemplateField Field, IReadOnlyDictionary<string, string?> Values, string Culture);

/// <summary>Fill in a template, preview it in the page's language, and adopt it (AD-6, AD-7).</summary>
public class PolicyModel(PolicyData policies, BusinessData business, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string AdoptedKey = "PolicyAdopted";

    [BindProperty(SupportsGet = true)] public string Code { get; set; } = "";
    [BindProperty] public Dictionary<string, string?> Values { get; set; } = new();
    [BindProperty] public DateOnly? AdoptedOn { get; set; }
    /// <summary>The language of the preview, from the preview buttons: the page's language unless the other one is asked for.</summary>
    [BindProperty] public string? PreviewIn { get; set; }

    public TemplateVersion? Template { get; private set; }
    public AdoptedPolicy? Latest { get; private set; }
    public IReadOnlyList<DocumentBlock> Preview { get; private set; } = [];
    public DateOnly Today => OntarioClock.Today;
    public string Culture => Cultures.Current(HttpContext);
    public string OtherCulture => Culture == "fr" ? "en" : "fr";
    public string PreviewCulture => PreviewIn == OtherCulture ? OtherCulture : Culture;

    private BusinessProfile? _business;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (Complice.Core.Policies.OwnPolicies.IdOf(Code) is { } ownPolicyId)
            return RedirectToPage("/App/OwnPolicy", new { culture = Culture, id = ownPolicyId });
        if (await LoadAsync(cancellationToken) is { } stop) return stop;

        var previous = Latest?.Values ?? [];
        Values = Template!.Fields.SelectMany(f => PolicyValues.ToForm(f, previous, Culture)).ToDictionary();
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
            var answers = PolicyValues.FromForm(field, Values).ToList();
            if (field.IsRequired && answers.All(a => a.Value.Length == 0)) ModelState.AddModelError($"Values[{field.FieldCode}]", t["FieldRequired"]);
            foreach (var (key, value) in answers) values[key] = value;
        }
        if (AdoptedOn is null) ModelState.AddModelError(nameof(AdoptedOn), t["DateRequired"]);
        else if (AdoptedOn > Today) ModelState.AddModelError(nameof(AdoptedOn), t["DateInFuture"]);
        else values[TemplateRenderer.PreparedOnField] = PolicyValues.PreparedOn(Latest, AdoptedOn.Value);

        BuildPreview();
        if (!ModelState.IsValid) return Page();

        // The business name at adoption time is part of the adopted text.
        values[TemplateRenderer.BusinessNameField] = _business!.LegalName;

        var hashes = PolicyText.ContentHashes(Template, values.ToDictionary(v => v.Key, v => (string?)v.Value), _business.LegalName);
        var result = await policies.AdoptAsync(
            UserClaims.TenantId(User)!.Value, UserClaims.UserId(User), Template.TemplateVersionId, values, AdoptedOn!.Value, hashes, cancellationToken);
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
        var language = PreviewCulture;
        var values = PolicyValues.ForCulture(Values, language);
        values[TemplateRenderer.BusinessNameField] = _business!.LegalName;
        values[TemplateRenderer.AdoptedOnField] = AdoptedOn?.ToLongText(language);
        if (AdoptedOn is { } on && DateOnly.TryParseExact(PolicyValues.PreparedOn(Latest, on), "yyyy-MM-dd", out var preparedOn))
            values[TemplateRenderer.PreparedOnField] = preparedOn.ToLongText(language);
        var labels = Template!.Fields.ToDictionary(f => f.FieldCode, f => f.Label(Culture));
        Preview = TemplateRenderer.Render(Template.Body(language), values,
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
