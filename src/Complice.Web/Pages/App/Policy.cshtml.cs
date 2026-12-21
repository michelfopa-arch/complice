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
/// One blank of a policy form: its answers so far (by key) and the page's language. <paramref name="FromKeyPeople"/>:
/// filled from the key people (roadmap #87); <paramref name="FromList"/>: a position from the list, both languages filled.
/// </summary>
public sealed record PolicyFieldInput(
    TemplateField Field, IReadOnlyDictionary<string, string?> Values, string Culture, bool FromKeyPeople = false, bool FromList = false,
    IReadOnlyList<(string From, string To)>? SameAsAbove = null);

/// <summary>Fill in a template, preview it in the page's language, and adopt it (AD-6, AD-7).</summary>
public class PolicyModel(PolicyData policies, BusinessData business, KeyPeopleData keyPeople, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string AdoptedKey = "PolicyAdopted";

    [BindProperty(SupportsGet = true)] public string Code { get; set; } = "";
    [BindProperty] public Dictionary<string, string?> Values { get; set; } = new();
    [BindProperty] public DateOnly? AdoptedOn { get; set; }
    /// <summary>The language of the preview, from the preview buttons: the page's language unless the other one is asked for.</summary>
    [BindProperty] public string? PreviewIn { get; set; }
    /// <summary>When the form was first shown (UTC, round trip "o"), kept through previews: measures the time to adopt (roadmap #87).</summary>
    [BindProperty] public DateTime? FormOpenedUtc { get; set; }

    public TemplateVersion? Template { get; private set; }
    public AdoptedPolicy? Latest { get; private set; }
    /// <summary>Quality round 3: opened right after the set-up questions (the note above the form says so).</summary>
    public bool JustSetUp { get; private set; }
    /// <summary>Which answers came from the key people, as they are now in the form.</summary>
    public PolicyPrefill? Prefill { get; private set; }
    /// <summary>Roadmap #87, slice E: when the answers shown were last saved as a draft (they were kept from then).</summary>
    public DateTime? DraftSavedUtc { get; private set; }

    /// <summary>Roadmap #87, slice H: opened by the guided pass ("Review and adopt, one after another"); <see cref="Skip"/>
    /// and <see cref="Done"/> carry what the owner skipped and adopted in it. Kept through previews (hidden fields).</summary>
    [BindProperty(SupportsGet = true)] public bool Pass { get; set; }
    [BindProperty(SupportsGet = true)] public string? Skip { get; set; }
    [BindProperty(SupportsGet = true)] public string? Done { get; set; }
    /// <summary>The guided pass as it stands, when this form is its next step ("Policy 2 of 5"); null otherwise.</summary>
    public GuidedPass? PassState { get; private set; }
    /// <summary>The address values of this page, keeping the pass going (Start over, a newer version).</summary>
    private object Here => PassState is null
        ? new { culture = Culture, code = Code }
        : new { culture = Culture, code = Code, pass = true, skip = PassState.SkipValue, done = PassState.DoneValue };

    public PolicyFieldInput FieldInput(TemplateField field) => new(field, Values, Culture,
        Prefill?.FromKeyPeople.Contains(field.FieldCode) == true, Prefill?.FromList.Contains(field.FieldCode) == true,
        field.FieldCode == SamePersonAsAbove.ButtonField(Template!.Fields) ? SamePersonAsAbove.KeyPairs(Template.Fields) : null);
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

        JustSetUp = TempData[BusinessModel.JustSetUpKey] is true;
        Values = Prefill!.Values;
        AdoptedOn = Today;
        // Roadmap #87, slice E: the answers typed last time and not adopted come back, over the pre-filled ones.
        if (await policies.GetDraftAsync(UserClaims.TenantId(User)!.Value, Code, cancellationToken) is { } draft)
        {
            Values = new Dictionary<string, string?>(Values);
            foreach (var (key, value) in draft.Values) Values[key] = value;
            if (draft.AdoptedOn is { } on && on <= Today) AdoptedOn = on;
            DraftSavedUtc = draft.UpdatedUtc;
            Prefill = Prefill.StillMatching(Values);
        }
        FormOpenedUtc = DateTime.UtcNow;
        BuildPreview();
        return Page();
    }

    public Task<IActionResult> OnPostPreviewAsync(CancellationToken cancellationToken) => PreviewAsync(false, cancellationToken);

    /// <summary>QT18-04: "Same person as above" without JavaScript: the signer's blanks take the complaints person's answers, then the preview.</summary>
    public Task<IActionResult> OnPostSamePersonAsync(CancellationToken cancellationToken) => PreviewAsync(true, cancellationToken);

    private async Task<IActionResult> PreviewAsync(bool copySamePerson, CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        ModelState.Clear();
        await SaveDraftAsync(cancellationToken);
        if (copySamePerson)
        {
            SamePersonAsAbove.Copy(Template!.Fields, Values);
            Prefill = Prefill!.StillMatching(Values);
        }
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
        // QA 2026-12-20 (m-02): the second person is there for when the first is involved, so it must be someone else.
        if (values.GetValueOrDefault("alternate_name")?.Trim() is { Length: > 0 } second
            && string.Equals(second, values.GetValueOrDefault("report_to_name")?.Trim(), StringComparison.CurrentCultureIgnoreCase))
            ModelState.AddModelError("Values[alternate_name]", t["SecondPersonSameAsFirst"]);
        if (AdoptedOn is null) ModelState.AddModelError(nameof(AdoptedOn), t["DateRequired"]);
        else if (AdoptedOn > Today) ModelState.AddModelError(nameof(AdoptedOn), t["DateInFuture"]);
        else values[TemplateRenderer.PreparedOnField] = PolicyValues.PreparedOn(Latest, AdoptedOn.Value);

        BuildPreview();
        if (!ModelState.IsValid)
        {
            await SaveDraftAsync(cancellationToken);
            return Page();
        }

        // The business name at adoption time is part of the adopted text.
        values[TemplateRenderer.BusinessNameField] = _business!.LegalName;

        var hashes = PolicyText.ContentHashes(Template, values.ToDictionary(v => v.Key, v => (string?)v.Value), _business.LegalName);
        // Roadmap #87, slice H: the owner's own click on Adopt, on this policy; the pass only records how it was opened.
        var result = await policies.AdoptAsync(
            UserClaims.TenantId(User)!.Value, UserClaims.UserId(User), Template.TemplateVersionId, values, AdoptedOn!.Value, hashes, cancellationToken,
            new AdoptTiming(FormOpenedUtc is { } opened ? DateTime.SpecifyKind(opened.Kind == DateTimeKind.Local ? opened.ToUniversalTime() : opened, DateTimeKind.Utc) : null,
                PassState is null ? AdoptTiming.Form : AdoptTiming.Guided));
        switch (result.Status)
        {
            case AdoptStatus.Adopted:
                if (PassState is { } pass)
                {
                    // Slice H: on to the next policy of the pass (or its summary); the pass never adopts anything itself.
                    var (skip, done) = pass.AfterAdopt(Code);
                    return RedirectToPage("/App/PolicyPass", new { culture = Culture, go = true, skip, done });
                }
                TempData[AdoptedKey] = true;
                // QT-13: a fragment of its own, so the URL does not keep the form's "#form-errors"; it opens on the next step (QT-05).
                return RedirectToPage("/App/PolicyDocument", null, new { culture = Culture, code = Code }, "adopted");
            case AdoptStatus.InvalidDate:
                ModelState.AddModelError(nameof(AdoptedOn), t["DateInFuture"]);
                return Page();
            case AdoptStatus.NotCurrent:
                return RedirectToPage(Here);
            case AdoptStatus.PlanRequired:
                TempData[BillingModel.MessageKey] = t["PlanRequiredPolicy"].Value;
                return RedirectToPage("/App/Billing", new { culture = Culture });
            default:
                ModelState.AddModelError("", t["FieldRequired"]);
                return Page();
        }
    }

    /// <summary>Roadmap #87, slice E: the form saves itself as the owner types (page.js, data-autosave); no page comes back.</summary>
    public async Task<IActionResult> OnPostAutoSaveAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop is RedirectToPageResult ? new UnauthorizedResult() : stop;
        await SaveDraftAsync(cancellationToken);
        return new NoContentResult();
    }

    /// <summary>"Start over": the draft goes and the form opens as it was before any answer was typed.</summary>
    public async Task<IActionResult> OnPostStartOverAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        await policies.RemoveDraftAsync(UserClaims.TenantId(User)!.Value, Code, cancellationToken);
        return RedirectToPage(Here);
    }

    private Task SaveDraftAsync(CancellationToken cancellationToken) =>
        policies.SaveDraftAsync(UserClaims.TenantId(User)!.Value, UserClaims.UserId(User), Code, Values,
            AdoptedOn is { } on && on <= Today ? on : null, cancellationToken);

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
        Prefill = PolicyPrefill.For(Template, Latest, await keyPeople.GetAsync(tenantId, cancellationToken), Culture);
        // After a post the form holds what was typed: a key person answer the owner changed is no longer "from key people".
        if (HttpMethods.IsPost(Request.Method)) Prefill = Prefill.StillMatching(Values);
        // Slice H: the pass bar shows only when this policy is the pass's next one (computed again, nothing stored).
        if (Pass && !string.Equals(Request.Query["handler"], "AutoSave", StringComparison.OrdinalIgnoreCase))
        {
            var state = GuidedPass.Of(await policies.ListAsync(tenantId, cancellationToken), GuidedPass.Parse(Skip), GuidedPass.Parse(Done));
            if (state.IsNext(Code)) PassState = state;
        }
        return null;
    }
}
