using Complice.Core.Billing;
using Complice.Core.Storage;
using Complice.Core.Subcontractors;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Reminders;
using Complice.Web.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// Subcontractors and their official documents (roadmap #101): per subcontractor, the documents of the business's
/// province (the CNESST attestation in Québec, the WSIB clearance in Ontario), each with its file, the
/// date obtained, the expiry date and the official page to get or check it. Tools only: Complice says what the official
/// page says the document is for, and tracks the dates. Seeing is free; recording needs a paid plan, like training.
/// Documents are never edited: a newer one replaces the older as the one that counts, a mistake is removed.
/// Roadmap item 104: the owner may also keep documents they choose to ask for (Revenu Québec attestation in Québec, liability
/// insurance, a licence, another named document), added under "Add another document"; the page never says they are
/// required, and each shows for a subcontractor only once one is on file.
/// </summary>
// Security review L9: a request well above the proof file limit is refused before it is read (Kestrel's default is 30 MB).
[RequestSizeLimit(2 * Complice.Core.Storage.ProofFile.MaxBytes)]
public class SubcontractorsModel(
    BusinessData business, SubcontractorData subcontractors, BillingData billing, IFileStore files, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string SavedKey = "SubcontractorsSaved";
    /// <summary>Quality round 3: the document form to open after a redirect (the first one, right after adding).</summary>
    public const string OpenKey = "SubcontractorsOpen";

    [BindProperty] public string? Name { get; set; }
    [BindProperty] public string? ContactEmail { get; set; }
    [BindProperty] public string? AccountNumber { get; set; }

    [BindProperty] public int? ContractorId { get; set; }
    [BindProperty] public string? DocTypeCode { get; set; }
    [BindProperty] public DateOnly? ObtainedOn { get; set; }
    [BindProperty] public DateOnly? ExpiresOn { get; set; }
    [BindProperty] public IFormFile? DocumentFile { get; set; }
    /// <summary>The owner's name for an "other" document.</summary>
    [BindProperty] public string? Label { get; set; }
    /// <summary>The form the document was sent from, to open it again with the error.</summary>
    [BindProperty] public string? FormSource { get; set; }
    /// <summary>Quality round 5: when the form was shown (UTC ticks), so a double click adds the subcontractor or the
    /// document once (see <see cref="SignaturesModel.ShownUtc"/>).</summary>
    [BindProperty] public long? ShownTicks { get; set; }
    public long NowTicks { get; } = DateTime.UtcNow.Ticks;

    public string JurisdictionCode { get; private set; } = "ON";
    public SubcontractorSnapshot Snapshot { get; private set; } = new([]);
    public string? SavedMessage { get; private set; }

    /// <summary>The document form left open after an error ("12-wsib_clearance"), with the error to show in it.</summary>
    public string? OpenForm { get; private set; }
    public string? FormError { get; private set; }

    public DateOnly Today => OntarioClock.Today;
    public string Culture => Cultures.Current(HttpContext);

    public static string FormKey(int contractorId, string code) => $"{contractorId}-{code}";

    /// <summary>The "Add another document" form of a subcontractor.</summary>
    public static string AddFormKey(int contractorId) => FormKey(contractorId, "add");

    /// <summary>The expiry date to show in a new document's form: from the source's validity, from today.</summary>
    public DateOnly? DefaultExpiry(string code) => SubcontractorDocuments.DefaultExpiry(code, Today);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!await LoadAsync(tenantId, cancellationToken)) return NotFound();
        SavedMessage = TempData[SavedKey] as string;
        OpenForm = TempData[OpenKey] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!await LoadAsync(tenantId, cancellationToken)) return NotFound();
        if (!await HasPlanAsync(tenantId, cancellationToken)) return PlanRequired();

        var name = Trim(Name, 200);
        if (name is null) ModelState.AddModelError(nameof(Name), t["SubNameRequired"]);
        var email = Trim(ContactEmail, 256);
        if (email is not null && !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            ModelState.AddModelError(nameof(ContactEmail), t["SubEmailInvalid"]);
        if (!ModelState.IsValid) return Page();

        var result = await subcontractors.AddAsync(tenantId, UserClaims.UserId(User), name!, email, Trim(AccountNumber, 40), cancellationToken,
            SignaturesModel.ShownUtc(ShownTicks));
        switch (result.Status)
        {
            case SubcontractorResultStatus.Saved:
                TempData[SavedKey] = t["SubAdded", name!].Value;
                // Quality round 3: the province's document form is open, the next step, one click less.
                if (result.Id is { } newId && SubcontractorDocuments.For(JurisdictionCode).FirstOrDefault(k => !k.IsOptional) is { } first)
                    TempData[OpenKey] = FormKey(newId, first.Code);
                return RedirectToPage(null, null, new { culture = Culture }, $"sub-{result.Id}");
            case SubcontractorResultStatus.PlanRequired:
                return PlanRequired();
            default:
                ModelState.AddModelError(nameof(Name), t["SubNameRequired"]);
                return Page();
        }
    }

    public async Task<IActionResult> OnPostRemoveAsync(int contractorId, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await subcontractors.RemoveAsync(tenantId, UserClaims.UserId(User), contractorId, cancellationToken))
            TempData[SavedKey] = t["SubRemoved"].Value;
        return RedirectToPage(new { culture = Culture });
    }

    public async Task<IActionResult> OnPostDocumentAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!await LoadAsync(tenantId, cancellationToken)) return NotFound();
        // Checked here first so that a free plan never leaves a file in storage.
        if (!await HasPlanAsync(tenantId, cancellationToken)) return PlanRequired();

        var row = Snapshot.Rows.FirstOrDefault(r => r.Subcontractor.ContractorId == ContractorId);
        var kind = SubcontractorDocuments.For(JurisdictionCode).FirstOrDefault(k => k.Code == DocTypeCode);
        if (row is null || kind is null) return RedirectToPage(new { culture = Culture });
        var id = row.Subcontractor.ContractorId;
        OpenForm = FormSource is { } source && source.StartsWith($"{id}-", StringComparison.Ordinal) ? source : FormKey(id, kind.Code);

        var label = SubcontractorDocuments.CleanLabel(kind.Code, Label);
        if (kind.NeedsLabel && label is null) return FormFailed("SubLabelRequired");
        if (ObtainedOn is null) return FormFailed("DateRequired");
        if (ObtainedOn > Today) return FormFailed("DateInFuture");
        if (ExpiresOn is { } end && end <= ObtainedOn) return FormFailed("SubExpiryBeforeObtained");
        var (upload, uploadError) = await ProofUpload.CheckAsync(DocumentFile, cancellationToken);
        if (uploadError is not null) return FormFailed(uploadError);

        SubcontractorFile? file = null;
        if (upload is not null)
        {
            var profile = await business.GetAsync(tenantId, cancellationToken);
            var (key, fileName, contentType) = await ProofUpload.SaveAsync(upload, files, profile!.PublicId, "subcontractors", cancellationToken);
            file = new SubcontractorFile(key, fileName, contentType);
        }

        var result = await subcontractors.AddDocumentAsync(tenantId, UserClaims.UserId(User),
            new NewSubcontractorDocument(id, kind.Code, ObtainedOn.Value, ExpiresOn, file, label), cancellationToken,
            SignaturesModel.ShownUtc(ShownTicks));
        // Quality round 5: the second click of a double click adds nothing; its copy of the file is not kept.
        if (result.Duplicate && file is not null) await files.DeleteAsync(file.FileKey, cancellationToken);
        switch (result.Status)
        {
            case SubcontractorResultStatus.Saved:
                TempData[SavedKey] = t[result.Replaced ? "SubDocReplaced" : "SubDocAdded", SubcontractorReminderText.DocName(t, kind.Code, label), row.Subcontractor.Name].Value;
                return RedirectToPage(null, null, new { culture = Culture }, $"sub-{id}");
            case SubcontractorResultStatus.PlanRequired:
                return PlanRequired();
            case SubcontractorResultStatus.InvalidDate:
                return FormFailed("DateInFuture");
            case SubcontractorResultStatus.InvalidExpiry:
                return FormFailed("SubExpiryBeforeObtained");
            default:
                return RedirectToPage(new { culture = Culture });
        }
    }

    public async Task<IActionResult> OnPostRemoveDocumentAsync(int documentId, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await subcontractors.RemoveDocumentAsync(tenantId, UserClaims.UserId(User), documentId, cancellationToken))
            TempData[SavedKey] = t["SubDocRemoved"].Value;
        return RedirectToPage(new { culture = Culture });
    }

    /// <summary>Sends a document's file back, only to the business that uploaded it (the procedure reads through RLS).</summary>
    public async Task<IActionResult> OnGetFileAsync(int id, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await subcontractors.GetFileAsync(tenantId, id, cancellationToken) is not { } file) return NotFound();
        var stream = await files.OpenReadAsync(file.FileKey, cancellationToken);
        if (stream is null) return NotFound();
        return File(stream, file.ContentType, file.FileName);
    }

    private IActionResult FormFailed(string key)
    {
        FormError = t[key];
        return Page();
    }

    private IActionResult PlanRequired()
    {
        TempData[BillingModel.MessageKey] = t["PlanRequiredSubcontractors"].Value;
        return RedirectToPage("/App/Billing", new { culture = Culture });
    }

    private async Task<bool> HasPlanAsync(int tenantId, CancellationToken cancellationToken) =>
        (await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures == true;

    private static string? Trim(string? value, int max) =>
        value?.Trim() is { Length: > 0 } v ? v[..Math.Min(v.Length, max)] : null;

    private async Task<bool> LoadAsync(int tenantId, CancellationToken cancellationToken)
    {
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null) return false;
        JurisdictionCode = profile.JurisdictionCode;
        Snapshot = await subcontractors.SnapshotAsync(tenantId, profile.JurisdictionCode, Today, cancellationToken);
        return true;
    }
}
