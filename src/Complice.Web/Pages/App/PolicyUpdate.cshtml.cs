using Complice.Core.Billing;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// A newer version of a policy the business adopted, usually after a law change: why it changed, what changes
/// in the business's own text, any new blanks, and adopting it in one click with the earlier answers.
/// </summary>
public class PolicyUpdateModel(
    PolicyData policies, BusinessData business, EmployeeData employees, IStringLocalizer<SharedResource> t) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Code { get; set; } = "";
    /// <summary>Answers to the blanks the earlier answers do not fill.</summary>
    [BindProperty] public Dictionary<string, string?> Values { get; set; } = new();

    public AdoptedPolicy? Adopted { get; private set; }
    public TemplateVersion? From { get; private set; }
    public TemplateVersion? To { get; private set; }
    public IReadOnlyList<TemplateVersionInfo> Reasons { get; private set; } = [];
    public IReadOnlyList<ChangeGroup> Changes { get; private set; } = [];
    public PolicyUpdatePlan? Plan { get; private set; }
    public int SignedCount { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    private BusinessProfile? _business;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        Values = Plan!.MissingFields.SelectMany(f => PolicyValues.ToForm(f, Plan.Values, Culture)).ToDictionary();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;

        var values = new Dictionary<string, string>();
        foreach (var field in To!.Fields)
        {
            // New blanks come from the form; the others keep the earlier answers, in each language.
            var answers = Plan!.MissingFields.Contains(field)
                ? PolicyValues.FromForm(field, Values).ToList()
                : PolicyValues.Keys(field.FieldCode).Where(Plan.Values.ContainsKey)
                    .Select(key => KeyValuePair.Create(key, PolicyValues.Clean(Plan.Values[key], field.MaxLength))).ToList();
            if (field.IsRequired && answers.All(a => a.Value.Length == 0)) ModelState.AddModelError($"Values[{field.FieldCode}]", t["FieldRequired"]);
            foreach (var (key, value) in answers) values[key] = value;
        }
        if (!ModelState.IsValid) return Page();

        // The business name at adoption time is part of the adopted text.
        values[TemplateRenderer.BusinessNameField] = _business!.LegalName;
        values[TemplateRenderer.PreparedOnField] = PolicyValues.PreparedOn(Adopted, OntarioClock.Today);

        var hashes = PolicyText.ContentHashes(To, values.ToDictionary(v => v.Key, v => (string?)v.Value), _business.LegalName);
        var result = await policies.AdoptAsync(
            UserClaims.TenantId(User)!.Value, UserClaims.UserId(User), To.TemplateVersionId, values, OntarioClock.Today, hashes, cancellationToken);
        switch (result.Status)
        {
            case AdoptStatus.Adopted:
                TempData[PolicyModel.AdoptedKey] = true;
                return RedirectToPage("/App/PolicyDocument", new { culture = Culture, code = Code });
            case AdoptStatus.PlanRequired:
                TempData[BillingModel.MessageKey] = t["PlanRequiredPolicy"].Value;
                return RedirectToPage("/App/Billing", new { culture = Culture });
            case AdoptStatus.FieldsMissing:
                ModelState.AddModelError("", t["FieldRequired"]);
                return Page();
            default:  // another version became current meanwhile: start again from it
                return RedirectToPage(new { culture = Culture, code = Code });
        }
    }

    /// <summary>Loads both versions and the comparison. Sends the user elsewhere when there is nothing to update.</summary>
    private async Task<IActionResult?> LoadAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        _business = await business.GetAsync(tenantId, cancellationToken);
        if (_business is null) return NotFound();

        Adopted = await policies.GetLatestAdoptionAsync(tenantId, Code, cancellationToken);
        if (Adopted is null) return RedirectToPage("/App/Policy", new { culture = Culture, code = Code });

        To = await policies.GetVersionAsync(_business.JurisdictionCode, Code, cancellationToken: cancellationToken);
        if (To is null) return NotFound();
        if (To.TemplateVersionId == Adopted.TemplateVersionId) return RedirectToPage("/App/PolicyDocument", new { culture = Culture, code = Code });
        From = await policies.GetVersionAsync(_business.JurisdictionCode, Code, Adopted.TemplateVersionId, cancellationToken);
        if (From is null) return NotFound();

        Reasons = PolicyData.Between(
            await policies.HistoryAsync(_business.JurisdictionCode, Code, cancellationToken), From.TemplateVersionId, To.TemplateVersionId);
        Plan = PolicyUpdate.Plan(From, To, Adopted.Values);

        // Both texts with the same date and name, so only what the law change touches shows as changed.
        var on = OntarioClock.Today.ToDateTime(TimeOnly.MinValue);
        var before = PolicyText.Render(From, Adopted.Values, _business.LegalName, on, Culture, Label);
        var afterValues = Plan.Values.ToDictionary();
        afterValues[TemplateRenderer.PreparedOnField] = PolicyValues.PreparedOn(Adopted, OntarioClock.Today);
        var after = PolicyText.Render(To, afterValues, _business.LegalName, on, Culture, Label);
        Changes = PolicyUpdate.Group(PolicyUpdate.Compare(before, after));

        SignedCount = (await employees.SignaturesForPolicyAsync(tenantId, Code, cancellationToken)).Employees.Count(s => s.SignedUtc is not null);
        return null;
    }

    /// <summary>An empty blank shows as its label, from either version.</summary>
    private string Label(string fieldCode) =>
        $"[{(To!.Fields.Concat(From?.Fields ?? []).FirstOrDefault(f => f.FieldCode == fieldCode)?.Label(Culture) ?? fieldCode)}]";
}
