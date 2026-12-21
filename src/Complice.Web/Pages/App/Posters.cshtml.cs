using Complice.Core.Billing;
using Complice.Core.Posters;
using Complice.Core.Storage;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// The posters and documents the business must post: which are up, since when, where, with an optional photo.
/// Seeing the list is free; recording needs a paid plan. Records are never changed: taking a poster down is a new record.
/// </summary>
// Security review L9: a request well above the proof file limit is refused before it is read (Kestrel's default is 30 MB).
[RequestSizeLimit(2 * Complice.Core.Storage.ProofFile.MaxBytes)]
public class PostersModel(
    BusinessData business, PosterData posters, BillingData billing, IFileStore files, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string SavedKey = "PosterSaved";

    [BindProperty(SupportsGet = true)] public string? Code { get; set; }
    [BindProperty] public DateOnly? PostedOn { get; set; }
    [BindProperty] public string? Location { get; set; }
    [BindProperty] public IFormFile? Photo { get; set; }

    public PosterSnapshot Snapshot { get; private set; } = new([]);
    public IReadOnlyList<PosterRecord> History { get; private set; } = [];
    public string? SavedMessage { get; private set; }
    public DateOnly Today => OntarioClock.Today;
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await LoadAsync(tenantId, cancellationToken) is null) return NotFound();
        PostedOn = Today;
        if (Code is not null && Snapshot.Rows.All(r => r.Poster.PosterCode != Code)) Code = null;
        SavedMessage = TempData[SavedKey] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostPostedAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var profile = await LoadAsync(tenantId, cancellationToken);
        if (profile is null) return NotFound();
        if (await PlanRequiredAsync(tenantId, cancellationToken) is { } billingPage) return billingPage;

        if (Code is null || Snapshot.Rows.All(r => r.Poster.PosterCode != Code)) ModelState.AddModelError(nameof(Code), t["PosterRequired"]);
        if (PostedOn is null) ModelState.AddModelError(nameof(PostedOn), t["DateRequired"]);
        else if (PostedOn > Today) ModelState.AddModelError(nameof(PostedOn), t["DateInFuture"]);
        var location = Location?.Trim() is { Length: > 0 } l ? l[..Math.Min(l.Length, 200)] : null;
        var (upload, uploadError) = await ProofUpload.CheckAsync(Photo, cancellationToken);
        if (uploadError is not null) ModelState.AddModelError(nameof(Photo), t[uploadError]);
        if (!ModelState.IsValid) return Page();

        PosterFile? photo = null;
        if (upload is not null)
        {
            var (key, name, contentType) = await ProofUpload.SaveAsync(upload, files, profile.PublicId, "posters", cancellationToken);
            photo = new PosterFile(key, name, contentType);
        }
        return await SaveAsync(tenantId, new NewPosterRecord(Code!, true, PostedOn, location, photo), "PosterSaved", cancellationToken);
    }

    public async Task<IActionResult> OnPostTakenDownAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await LoadAsync(tenantId, cancellationToken) is null) return NotFound();
        if (await PlanRequiredAsync(tenantId, cancellationToken) is { } billingPage) return billingPage;
        if (Code is null || Snapshot.Rows.All(r => r.Poster.PosterCode != Code)) return NotFound();
        return await SaveAsync(tenantId, new NewPosterRecord(Code, false, null, null, null), "PosterTakenDownSaved", cancellationToken);
    }

    /// <summary>Sends a photo back, only to the business that uploaded it (the procedure reads through RLS).</summary>
    public async Task<IActionResult> OnGetPhotoAsync(int id, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await posters.GetFileAsync(tenantId, id, cancellationToken) is not { } file) return NotFound();
        var stream = await files.OpenReadAsync(file.FileKey, cancellationToken);
        return stream is null ? NotFound() : File(stream, file.ContentType, file.FileName);
    }

    private async Task<IActionResult> SaveAsync(int tenantId, NewPosterRecord record, string messageKey, CancellationToken cancellationToken)
    {
        switch (await posters.AddAsync(tenantId, UserClaims.UserId(User), record, cancellationToken))
        {
            case AddPosterStatus.Added:
                TempData[SavedKey] = t[messageKey].Value;
                return RedirectToPage(new { culture = Culture });
            case AddPosterStatus.PlanRequired:
                TempData[BillingModel.MessageKey] = t["PlanRequiredPosters"].Value;
                return RedirectToPage("/App/Billing", new { culture = Culture });
            case AddPosterStatus.InvalidDate:
                ModelState.AddModelError(nameof(PostedOn), t["DateInFuture"]);
                return Page();
            default:
                return NotFound();
        }
    }

    /// <summary>Checked before any file is saved, so a free plan never leaves a photo in storage.</summary>
    private async Task<IActionResult?> PlanRequiredAsync(int tenantId, CancellationToken cancellationToken)
    {
        if ((await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures == true) return null;
        TempData[BillingModel.MessageKey] = t["PlanRequiredPosters"].Value;
        return RedirectToPage("/App/Billing", new { culture = Culture });
    }

    private async Task<BusinessProfile?> LoadAsync(int tenantId, CancellationToken cancellationToken)
    {
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null) return null;
        Snapshot = await posters.ForTenantAsync(tenantId, profile.JurisdictionCode, Today, cancellationToken);
        History = await posters.RecordsAsync(tenantId, cancellationToken);
        return profile;
    }
}
