using Complice.Core.Billing;
using Complice.Core.Contracts;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>A template the owner can say their own policy replaces: its obligation is then marked done.</summary>
public sealed record ReplaceableTemplate(string ObligationCode, string Title);

/// <summary>
/// Add or edit a policy the business wrote itself (roadmap #40). Saving adopts it: employees sign it by link, and it
/// goes in the binder, the new-hire pack and the export like an adopted template. The owner picks when to review it
/// (roadmap item 108). A policy that is a PDF (roadmap item 109) keeps its file, or takes a new one, with its title and language.
/// </summary>
[RequestSizeLimit(ContractPdf.MaxBytes + 1024 * 1024)]
public class OwnPolicyModel(
    PolicyData policies, BusinessData business, BillingData billing, OwnPolicyFiles ownFiles, IStringLocalizer<SharedResource> t) : PageModel
{
    [BindProperty(SupportsGet = true)] public int? Id { get; set; }
    [BindProperty] public string? TitleEn { get; set; }
    [BindProperty] public string? TitleFr { get; set; }
    [BindProperty] public string? BodyEn { get; set; }
    [BindProperty] public string? BodyFr { get; set; }
    [BindProperty] public string? ObligationCode { get; set; }
    [BindProperty] public bool Attest { get; set; }
    [BindProperty] public DateOnly? AdoptedOn { get; set; }
    /// <summary>Roadmap item 108: 12, 24 or 0 (no reminder).</summary>
    [BindProperty] public int? ReviewMonths { get; set; }
    /// <summary>Roadmap item 109, a PDF policy: its one title, its language ("en", "fr", "both") and an optional new file.</summary>
    [BindProperty] public string? PdfTitle { get; set; }
    [BindProperty] public string? PdfLanguage { get; set; }
    [BindProperty] public IFormFile? NewPdf { get; set; }

    public AdoptedPolicy? Latest { get; private set; }
    public IReadOnlyList<ReplaceableTemplate> Templates { get; private set; } = [];
    public bool IsQuebec { get; private set; }
    public bool IsPdf => Latest?.Pdf is not null;
    public DateOnly Today => OntarioClock.Today;
    public string Culture => Cultures.Current(HttpContext);
    /// <summary>The page's language first, except in Québec where French comes first.</summary>
    public IReadOnlyList<string> Languages => IsQuebec || Culture == "fr" ? ["fr", "en"] : ["en", "fr"];

    private BusinessProfile? _business;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (Latest is { } latest)
        {
            (TitleEn, TitleFr, BodyEn, BodyFr) = (latest.TitleEn, latest.TitleFr, latest.BodyEn, latest.BodyFr);
            ObligationCode = latest.ObligationCode;
            Attest = latest.ObligationCode is not null;
            PdfTitle = latest.TitleFr is not null && (IsQuebec || Culture == "fr") ? latest.TitleFr : latest.TitleEn ?? latest.TitleFr;
            PdfLanguage = OwnPolicies.LanguageOf(latest.TitleEn, latest.TitleFr);
        }
        ReviewMonths = OwnPolicies.CleanReview(Latest?.ReviewMonths);
        AdoptedOn = Today;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;

        string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        ObligationCode = Templates.Any(p => p.ObligationCode == ObligationCode) ? ObligationCode : null;
        ReviewMonths = OwnPolicies.CleanReview(ReviewMonths);

        (byte[] Bytes, ContractPdfCheck Check, string FileName)? upload = null;
        if (IsPdf)
        {
            // Roadmap item 109: one title in the document's languages; the file stays unless a new one is given.
            PdfTitle = Clean(PdfTitle);
            PdfLanguage = PdfLanguage is "en" or "fr" or "both" ? PdfLanguage : "en";
            if (PdfTitle is null) ModelState.AddModelError(nameof(PdfTitle), t["OwnPdfTitleRequired"]);
            else if (PdfTitle.Length > OwnPolicies.MaxTitleLength) ModelState.AddModelError(nameof(PdfTitle), t["OwnPolicyTooLong", OwnPolicies.MaxTitleLength]);
            if (IsQuebec && PdfLanguage == "en") ModelState.AddModelError(nameof(PdfLanguage), t["OwnPdfFrenchRequired"]);
            if (NewPdf is { Length: > 0 })
            {
                var (bytes, check) = await OwnPolicyPdfsModel.ReadAsync(NewPdf, cancellationToken);
                if (check.IsOk) upload = (bytes!, check, ContractsModel.CleanName(NewPdf.FileName));
                else ModelState.AddModelError(nameof(NewPdf), t[ContractPdf.MessageKey(check.Status)]);
            }
            (TitleEn, TitleFr) = PdfTitle is null ? (null, null) : OwnPolicies.Titles(PdfTitle, PdfLanguage);
            (BodyEn, BodyFr) = (null, null);
        }
        else
        {
            (TitleEn, TitleFr, BodyEn, BodyFr) = (Clean(TitleEn), Clean(TitleFr), Clean(BodyEn), Clean(BodyFr));
            if ((TitleEn is null) != (BodyEn is null) || (TitleFr is null) != (BodyFr is null) || (TitleEn is null && TitleFr is null))
                ModelState.AddModelError("", t["OwnPolicyTextMissing"]);
            else if (IsQuebec && TitleFr is null)
                ModelState.AddModelError("", t["OwnPolicyFrenchMissing"]);
            if ((TitleEn?.Length ?? 0) > OwnPolicies.MaxTitleLength || (TitleFr?.Length ?? 0) > OwnPolicies.MaxTitleLength)
                ModelState.AddModelError("", t["OwnPolicyTooLong", OwnPolicies.MaxTitleLength]);
            if ((BodyEn?.Length ?? 0) > OwnPolicies.MaxBodyLength || (BodyFr?.Length ?? 0) > OwnPolicies.MaxBodyLength)
                ModelState.AddModelError("", t["OwnPolicyTooLong", OwnPolicies.MaxBodyLength.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo(Culture))]);
        }
        if (ObligationCode is not null && !Attest) ModelState.AddModelError(nameof(Attest), t["OwnPolicyAttestRequired"]);
        if (AdoptedOn is null) ModelState.AddModelError(nameof(AdoptedOn), t["DateRequired"]);
        else if (AdoptedOn > Today) ModelState.AddModelError(nameof(AdoptedOn), t["DateInFuture"]);
        if (!ModelState.IsValid) return Page();

        var tenantId = UserClaims.TenantId(User)!.Value;
        ContentHashes? hashes = null;
        if (!IsPdf)
        {
            var version = OwnPolicies.AsVersion(Id ?? 0, ObligationCode, TitleEn, TitleFr, BodyEn, BodyFr, AdoptedOn!.Value.ToDateTime(TimeOnly.MinValue));
            hashes = PolicyText.ContentHashes(version, new Dictionary<string, string?>(), _business!.LegalName);
        }
        NewOwnPolicyDraft? newFile = null;
        if (upload is { } file)
        {
            var key = await ownFiles.SaveAsync(_business!.PublicId, file.Bytes, cancellationToken);
            newFile = new NewOwnPolicyDraft(PdfTitle!, PdfLanguage!, key, file.FileName, file.Bytes.Length, file.Check.PageCount, file.Check.Sha256!);
        }
        var result = await policies.SaveOwnAsync(tenantId, UserClaims.UserId(User), Id,
            new OwnPolicyInput(TitleEn, TitleFr, BodyEn, BodyFr, ObligationCode, AdoptedOn!.Value, ReviewMonths), hashes, newFile, cancellationToken);
        if (result.Status != OwnPolicySaveStatus.Saved && newFile is not null)
            await ownFiles.DeleteAsync(newFile.FileKey, cancellationToken);   // nothing points to it
        switch (result.Status)
        {
            case OwnPolicySaveStatus.Saved:
                TempData[PolicyModel.AdoptedKey] = true;
                return RedirectToPage("/App/PolicyDocument", new { culture = Culture, code = OwnPolicies.Code(result.OwnPolicyId!.Value) });
            case OwnPolicySaveStatus.InvalidDate:
                ModelState.AddModelError(nameof(AdoptedOn), t["DateInFuture"]);
                return Page();
            case OwnPolicySaveStatus.PlanRequired:
                return PlanRequired();
            case OwnPolicySaveStatus.NotFound:
                return RedirectToPage("/App/Policies", new { culture = Culture });
            default:
                ModelState.AddModelError("", t[IsPdf ? (IsQuebec ? "OwnPdfFrenchRequired" : "OwnPdfTitleRequired")
                    : IsQuebec ? "OwnPolicyFrenchMissing" : "OwnPolicyTextMissing"]);
                return Page();
        }
    }

    public async Task<IActionResult> OnPostRemoveAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (Id is not { } id) return NotFound();
        await policies.RemoveOwnAsync(UserClaims.TenantId(User)!.Value, UserClaims.UserId(User), id, cancellationToken);
        TempData[PoliciesModel.MessageKey] = t["OwnPolicyRemoved"].Value;
        return RedirectToPage("/App/Policies", new { culture = Culture });
    }

    private IActionResult PlanRequired()
    {
        TempData[BillingModel.MessageKey] = t["PlanRequiredOwnPolicy"].Value;
        return RedirectToPage("/App/Billing", new { culture = Culture });
    }

    /// <summary>Loads the business, its templates and the policy being edited. Returns a result to stop with, if any.</summary>
    private async Task<IActionResult?> LoadAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        _business = await business.GetAsync(tenantId, cancellationToken);
        if (_business is null) return NotFound();
        IsQuebec = _business.JurisdictionCode == "QC";

        if ((await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures != true) return PlanRequired();

        if (Id is { } id)
        {
            Latest = await policies.GetLatestAdoptionAsync(tenantId, OwnPolicies.Code(id), cancellationToken);
            if (Latest is null) return RedirectToPage("/App/Policies", new { culture = Culture });
        }

        Templates = (await policies.ListAsync(tenantId, cancellationToken))
            .GroupBy(p => p.ObligationCode)
            .Select(g => new ReplaceableTemplate(g.Key, g.First().Title(Culture)))
            .ToList();
        return null;
    }
}
