using Complice.Core.Billing;
using Complice.Core.Contracts;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>A draft as posted by the review screen.</summary>
public sealed class DraftForm
{
    public int Id { get; set; }
    public string? Title { get; set; }
    public string? Language { get; set; }
    public string? ObligationCode { get; set; }
}

/// <summary>
/// "Add several PDFs" (roadmap item 109, step 1; docs/design/own-policy-pdfs-2026-12-16.md): the owner uploads up to 20 PDFs
/// of policies the business already has. Each becomes a draft named after its file; one review screen sets the titles,
/// the languages, one adoption date and the review (roadmap item 108), and "Adopt all" adopts them. Nothing is adopted
/// before that click. The PDF is the policy: no text is extracted, changed or judged. The checks are the contracts' (#102).
/// </summary>
[RequestSizeLimit(OwnPolicies.MaxDraftFiles * ContractPdf.MaxBytes + 1024 * 1024)]
[RequestFormLimits(MultipartBodyLengthLimit = OwnPolicies.MaxDraftFiles * ContractPdf.MaxBytes + 1024 * 1024)]
public class OwnPolicyPdfsModel(
    PolicyData policies, BusinessData business, BillingData billing, OwnPolicyFiles ownFiles, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string MessageKey = "OwnPdfsMessage";

    [BindProperty] public List<IFormFile> Files { get; set; } = [];
    [BindProperty] public List<DraftForm> Drafts { get; set; } = [];
    [BindProperty] public DateOnly? AdoptedOn { get; set; }
    [BindProperty] public int? ReviewMonths { get; set; }
    [BindProperty] public bool Attest { get; set; }

    public IReadOnlyList<OwnPolicyDraft> Waiting { get; private set; } = [];
    public IReadOnlyList<ReplaceableTemplate> Templates { get; private set; } = [];
    public bool IsQuebec { get; private set; }
    /// <summary>Files refused at the last upload, each with its reason.</summary>
    public List<string> Refused { get; private set; } = [];
    public string? Message { get; private set; }
    public DateOnly Today => OntarioClock.Today;
    public string Culture => Cultures.Current(HttpContext);
    public int Room => Math.Max(0, OwnPolicies.MaxDraftFiles - Waiting.Count);

    private BusinessProfile? _business;

    /// <summary>The draft's values on screen: as posted (kept after a refused "Adopt all" or a removal), else as stored.</summary>
    public DraftForm Shown(OwnPolicyDraft draft) =>
        Drafts.FirstOrDefault(d => d.Id == draft.OwnPolicyDraftId)
        ?? new DraftForm { Id = draft.OwnPolicyDraftId, Title = draft.Title, Language = draft.Language };

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (TempData[MessageKey] is string message) Message = message;
        if (TempData[MessageKey + "Refused"] is string refused) Refused = refused.Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList();
        AdoptedOn = Today;
        ReviewMonths = OwnPolicies.DefaultReviewMonths;
        return Page();
    }

    /// <summary>Checks and keeps each PDF as a draft; the others are named with their reason.</summary>
    public async Task<IActionResult> OnPostUploadAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        var files = Files.Where(f => f.Length > 0 || !string.IsNullOrEmpty(f.FileName)).ToList();
        if (files.Count == 0)
        {
            ModelState.AddModelError(nameof(Files), t["OwnPdfChooseFiles"]);
            return Page();
        }
        if (files.Count > Room)
        {
            ModelState.AddModelError(nameof(Files), t["OwnPdfTooManyFiles", OwnPolicies.MaxDraftFiles, Room]);
            return Page();
        }

        var tenantId = UserClaims.TenantId(User)!.Value;
        var language = IsQuebec || Culture == "fr" ? "fr" : "en";
        var added = 0;
        var refused = new List<string>();
        foreach (var file in files)
        {
            var name = ContractsModel.CleanName(file.FileName);
            var (bytes, check) = await ReadAsync(file, cancellationToken);
            if (!check.IsOk)
            {
                refused.Add(t["OwnPdfFileRefused", name, t[ContractPdf.MessageKey(check.Status)].Value].Value);
                continue;
            }
            var key = await ownFiles.SaveAsync(_business!.PublicId, bytes!, cancellationToken);
            var (status, _) = await policies.AddDraftAsync(tenantId, UserClaims.UserId(User),
                new NewOwnPolicyDraft(OwnPolicies.TitleFromFileName(name), language, key, name, bytes!.Length, check.PageCount, check.Sha256!), cancellationToken);
            if (status == DraftStatus.Done)
            {
                added++;
                continue;
            }
            await ownFiles.DeleteAsync(key, cancellationToken);   // nothing points to it
            if (status == DraftStatus.PlanRequired) return PlanRequired();
            refused.Add(t["OwnPdfFileRefused", name, t["OwnPdfTooManyFiles", OwnPolicies.MaxDraftFiles, 0].Value].Value);
        }

        if (added > 0) TempData[MessageKey] = t["OwnPdfAdded", added].Value;
        if (refused.Count > 0) TempData[MessageKey + "Refused"] = string.Join('\n', refused);
        return RedirectToPage(new { culture = Culture });
    }

    /// <summary>Removes one draft and its file; the edits made to the others stay on screen.</summary>
    public async Task<IActionResult> OnPostRemoveAsync(int draft, CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        var tenantId = UserClaims.TenantId(User)!.Value;
        if (await policies.RemoveDraftAsync(tenantId, draft, cancellationToken) is { } key)
            await ownFiles.DeleteAsync(key, cancellationToken);
        Waiting = await policies.ListDraftsAsync(tenantId, cancellationToken);
        Drafts = Drafts.Where(d => d.Id != draft).ToList();
        Message = t["OwnPdfRemoved"].Value;
        ModelState.Clear();
        return Page();
    }

    /// <summary>"Adopt all": every draft on screen, with its title and language, on one date, with one review choice.</summary>
    public async Task<IActionResult> OnPostAdoptAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        var waiting = Waiting.Select(d => d.OwnPolicyDraftId).ToHashSet();
        var choices = new List<DraftChoice>();
        foreach (var draft in Drafts.Where(d => waiting.Contains(d.Id)))
        {
            draft.Title = string.IsNullOrWhiteSpace(draft.Title) ? null : draft.Title.Trim();
            draft.Language = draft.Language is "en" or "fr" or "both" ? draft.Language : "en";
            draft.ObligationCode = Templates.Any(p => p.ObligationCode == draft.ObligationCode) ? draft.ObligationCode : null;
            if (draft.Title is null) ModelState.AddModelError($"Drafts[{draft.Id}]", t["OwnPdfTitleRequired"]);
            else if (draft.Title.Length > OwnPolicies.MaxTitleLength) ModelState.AddModelError($"Drafts[{draft.Id}]", t["OwnPolicyTooLong", OwnPolicies.MaxTitleLength]);
            if (IsQuebec && draft.Language == "en") ModelState.AddModelError($"Drafts[{draft.Id}]", t["OwnPdfFrenchRequired"]);
            choices.Add(new DraftChoice(draft.Id, draft.Title, draft.Language, draft.ObligationCode));
        }
        if (choices.Count == 0) return RedirectToPage(new { culture = Culture });
        if (choices.Any(c => c.ObligationCode is not null) && !Attest) ModelState.AddModelError(nameof(Attest), t["OwnPolicyAttestRequired"]);
        if (AdoptedOn is null) ModelState.AddModelError(nameof(AdoptedOn), t["DateRequired"]);
        else if (AdoptedOn > Today) ModelState.AddModelError(nameof(AdoptedOn), t["DateInFuture"]);
        ReviewMonths = OwnPolicies.CleanReview(ReviewMonths);
        if (!ModelState.IsValid) return Page();

        var (status, adopted) = await policies.AdoptDraftsAsync(UserClaims.TenantId(User)!.Value, UserClaims.UserId(User),
            choices, AdoptedOn!.Value, ReviewMonths.Value, cancellationToken);
        switch (status)
        {
            case DraftStatus.Done:
                TempData[PoliciesModel.MessageKey] = t["OwnPdfAdopted", adopted].Value;
                return RedirectToPage("/App/Policies", null, new { culture = Culture }, "own");
            case DraftStatus.PlanRequired:
                return PlanRequired();
            case DraftStatus.InvalidDate:
                ModelState.AddModelError(nameof(AdoptedOn), t["DateInFuture"]);
                return Page();
            case DraftStatus.NotFound:
                // Adopted or removed in another tab meanwhile: the page shows what is left.
                return RedirectToPage(new { culture = Culture });
            default:
                ModelState.AddModelError("", t[IsQuebec ? "OwnPdfFrenchRequired" : "OwnPdfTitleRequired"]);
                return Page();
        }
    }

    /// <summary>The PDF of a draft, for the owner to look at before adopting it.</summary>
    public async Task<IActionResult> OnGetFileAsync(int draft, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if ((await policies.ListDraftsAsync(tenantId, cancellationToken)).FirstOrDefault(d => d.OwnPolicyDraftId == draft) is not { } found)
            return NotFound();
        return await Signing.PolicyFiles.InlineAsync(this, ownFiles,
            new PolicyPdf(found.FileKey, found.FileName, found.PageCount, found.FileHash), cancellationToken);
    }

    /// <summary>Reads an uploaded file and checks it with the contract rules (#102): PDF, 10 MB, 50 pages, not encrypted.</summary>
    public static async Task<(byte[]? Bytes, ContractPdfCheck Check)> ReadAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length == 0) return (null, new ContractPdfCheck(ContractPdfStatus.Empty));
        if (file.Length > ContractPdf.MaxBytes) return (null, new ContractPdfCheck(ContractPdfStatus.TooLarge));
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();
        var check = ContractPdf.Inspect(bytes, file.FileName);
        return (check.IsOk ? bytes : null, check);
    }

    private IActionResult PlanRequired()
    {
        TempData[BillingModel.MessageKey] = t["PlanRequiredOwnPolicy"].Value;
        return RedirectToPage("/App/Billing", new { culture = Culture });
    }

    private async Task<IActionResult?> LoadAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        _business = await business.GetAsync(tenantId, cancellationToken);
        if (_business is null) return NotFound();
        IsQuebec = _business.JurisdictionCode == "QC";
        if ((await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures != true) return PlanRequired();
        Waiting = await policies.ListDraftsAsync(tenantId, cancellationToken);
        Templates = (await policies.ListAsync(tenantId, cancellationToken))
            .GroupBy(p => p.ObligationCode)
            .Select(g => new ReplaceableTemplate(g.Key, g.First().Title(Culture)))
            .ToList();
        return null;
    }
}
