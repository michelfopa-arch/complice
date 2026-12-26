using Complice.Core.Billing;
using Complice.Core.Employees;
using Complice.Core.Storage;
using Complice.Core.Tenants;
using Complice.Core.Training;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// Who completed which training and when, with the certificate. Seeing the status is free; recording needs a paid plan.
/// Records are never edited: a mistake is removed and entered again.
/// Roadmap #95: one course, everyone who attended ticked, today's date and the course's usual validity by default; one
/// save records them all. Opened from an employee's page (?employeeIds=5), that person is ticked.
/// </summary>
// Security review L9: a request well above the proof file limit is refused before it is read (Kestrel's default is 30 MB).
[RequestSizeLimit(2 * Complice.Core.Storage.ProofFile.MaxBytes)]
public class TrainingModel(
    BusinessData business, TrainingData training, TrainingOverview overview, EmployeeData employees, BillingData billing,
    IFileStore files, IStringLocalizer<SharedResource> t, OwnTrainingData ownTrainings) : PageModel
{
    public const string SavedKey = "TrainingSaved";

    [BindProperty(SupportsGet = true)] public List<int> EmployeeIds { get; set; } = [];
    [BindProperty(SupportsGet = true)] public string? TrainingCode { get; set; }
    [BindProperty] public DateOnly? CompletedOn { get; set; }
    [BindProperty] public DateOnly? ExpiresOn { get; set; }
    [BindProperty] public string? Provider { get; set; }
    [BindProperty] public IFormFile? Certificate { get; set; }

    public TrainingSnapshot Snapshot { get; private set; } = new([]);
    public IReadOnlyList<TrainingRecord> Records { get; private set; } = [];
    public IReadOnlyList<Employee> ActiveEmployees { get; private set; } = [];
    /// <summary>Roadmap #39: the trainings the business imported, sent to its staff like a policy.</summary>
    public IReadOnlyList<OwnTrainingSummary> OwnTrainings { get; private set; } = [];
    public string? SavedMessage { get; private set; }
    public DateOnly Today => OntarioClock.Today;
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!await LoadAsync(tenantId, cancellationToken)) return NotFound();
        CompletedOn = Today;
        if (TrainingCode is not null && Snapshot.Courses.All(c => c.Course.TrainingCode != TrainingCode)) TrainingCode = null;
        if (Snapshot.Courses.Count == 1) TrainingCode ??= Snapshot.Courses[0].Course.TrainingCode;
        EmployeeIds = EmployeeIds.Where(id => ActiveEmployees.Any(e => e.EmployeeId == id)).Distinct().ToList();
        SavedMessage = TempData[SavedKey] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!await LoadAsync(tenantId, cancellationToken)) return NotFound();

        // Checked here first so that a free plan never leaves a certificate in storage.
        if ((await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures != true)
        {
            TempData[BillingModel.MessageKey] = t["PlanRequiredTraining"].Value;
            return RedirectToPage("/App/Billing", new { culture = Culture });
        }

        EmployeeIds = EmployeeIds.Distinct().ToList();
        if (EmployeeIds.Count == 0 || EmployeeIds.Any(id => ActiveEmployees.All(e => e.EmployeeId != id)))
            ModelState.AddModelError(nameof(EmployeeIds), t["TrainingPeopleRequired"]);
        if (TrainingCode is null || Snapshot.Courses.All(c => c.Course.TrainingCode != TrainingCode))
            ModelState.AddModelError(nameof(TrainingCode), t["TrainingCourseRequired"]);
        if (CompletedOn is null) ModelState.AddModelError(nameof(CompletedOn), t["DateRequired"]);
        else if (CompletedOn > Today) ModelState.AddModelError(nameof(CompletedOn), t["DateInFuture"]);
        if (ExpiresOn is { } expires && CompletedOn is { } completed && expires <= completed)
            ModelState.AddModelError(nameof(ExpiresOn), t["TrainingExpiryBeforeCompletion"]);
        var provider = Provider?.Trim() is { Length: > 0 } p ? p[..Math.Min(p.Length, 200)] : null;

        var (upload, uploadError) = await ProofUpload.CheckAsync(Certificate, cancellationToken);
        if (uploadError is not null) ModelState.AddModelError(nameof(Certificate), t[uploadError]);
        if (!ModelState.IsValid) return Page();

        TrainingFile? certificate = null;
        if (upload is not null)
        {
            var profile = await business.GetAsync(tenantId, cancellationToken);
            var (key, name, contentType) = await ProofUpload.SaveAsync(upload, files, profile!.PublicId, "training", cancellationToken);
            certificate = new TrainingFile(key, name, contentType);
        }

        var result = await training.AddManyAsync(tenantId, UserClaims.UserId(User),
            new NewTrainingSession(EmployeeIds, TrainingCode!, CompletedOn!.Value, ExpiresOn, provider, certificate), cancellationToken);
        switch (result.Status)
        {
            case AddTrainingStatus.Added:
                TempData[SavedKey] = result.TrainingRecordIds.Count == 1
                    ? t["TrainingSavedFor", ActiveEmployees.First(e => e.EmployeeId == EmployeeIds[0]).FullName].Value
                    : t["TrainingSavedMany", result.TrainingRecordIds.Count].Value;
                return RedirectToPage(new { culture = Culture });
            case AddTrainingStatus.PlanRequired:
                TempData[BillingModel.MessageKey] = t["PlanRequiredTraining"].Value;
                return RedirectToPage("/App/Billing", new { culture = Culture });
            case AddTrainingStatus.InvalidDate:
                ModelState.AddModelError(nameof(CompletedOn), t["DateInFuture"]);
                return Page();
            case AddTrainingStatus.InvalidExpiry:
                ModelState.AddModelError(nameof(ExpiresOn), t["TrainingExpiryBeforeCompletion"]);
                return Page();
            default:
                // An employee archived or a course removed between showing the form and saving it.
                ModelState.AddModelError(nameof(EmployeeIds), t["TrainingPeopleRequired"]);
                return Page();
        }
    }

    public async Task<IActionResult> OnPostRemoveAsync(int trainingRecordId, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await training.RemoveAsync(tenantId, UserClaims.UserId(User), trainingRecordId, cancellationToken))
            TempData[SavedKey] = t["TrainingRemoved"].Value;
        return RedirectToPage(new { culture = Culture });
    }

    /// <summary>Sends a certificate back, only to the business that uploaded it (the procedure reads through RLS).</summary>
    public async Task<IActionResult> OnGetCertificateAsync(int id, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await training.GetFileAsync(tenantId, id, cancellationToken) is not { } file) return NotFound();
        var stream = await files.OpenReadAsync(file.FileKey, cancellationToken);
        if (stream is null) return NotFound();
        return File(stream, file.ContentType, file.FileName);
    }

    private async Task<bool> LoadAsync(int tenantId, CancellationToken cancellationToken)
    {
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null) return false;
        Snapshot = await overview.ForTenantAsync(tenantId, profile.JurisdictionCode, Today, cancellationToken);
        Records = await training.RecordsAsync(tenantId, null, cancellationToken);
        ActiveEmployees = await employees.ListAsync(tenantId, false, cancellationToken);
        OwnTrainings = await ownTrainings.ListAsync(tenantId, cancellationToken);
        return true;
    }
}
