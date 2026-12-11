using Complice.Core.Policies;
using Complice.Core.Posters;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Complice.Core.Training;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>One obligation of the business: what it asks, its sources, its status, and the record of what was done (AD-7).</summary>
public class ObligationModel(
    ObligationData obligations, PolicyData policies, BusinessData business, TrainingData training, PosterData posters, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string RecordedKey = "EvidenceRecorded";

    [BindProperty(SupportsGet = true)] public string Code { get; set; } = "";
    [BindProperty] public DateOnly? CompletedOn { get; set; }
    [BindProperty] public string? Note { get; set; }

    public Obligation? Obligation { get; private set; }
    public IReadOnlyList<EvidenceEntry> History { get; private set; } = [];
    public PolicySummary? Template { get; private set; }
    /// <summary>The obligation is proven by employees' training, recorded on the training page.</summary>
    public bool HasTraining { get; private set; }
    /// <summary>The obligation asks for posters, recorded on the posters page.</summary>
    public bool HasPosters { get; private set; }
    public bool JustRecorded { get; private set; }
    public DateOnly Today => OntarioClock.Today;
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await LoadAsync(cancellationToken)) return NotFoundOrSetup();
        CompletedOn = Today;
        JustRecorded = TempData[RecordedKey] is true;
        return Page();
    }

    public async Task<IActionResult> OnPostDoneAsync(CancellationToken cancellationToken)
    {
        if (!await LoadAsync(cancellationToken)) return NotFoundOrSetup();

        if (CompletedOn is null) ModelState.AddModelError(nameof(CompletedOn), t["DateRequired"]);
        else if (CompletedOn > Today) ModelState.AddModelError(nameof(CompletedOn), t["DateInFuture"]);
        if (Note?.Length > 500) Note = Note[..500];
        if (!ModelState.IsValid) return Page();

        return await RecordAsync(isDone: true, CompletedOn, Note, cancellationToken);
    }

    public async Task<IActionResult> OnPostUndoAsync(CancellationToken cancellationToken)
    {
        if (!await LoadAsync(cancellationToken)) return NotFoundOrSetup();
        return await RecordAsync(isDone: false, completedOn: null, note: null, cancellationToken);
    }

    private async Task<IActionResult> RecordAsync(bool isDone, DateOnly? completedOn, string? note, CancellationToken cancellationToken)
    {
        var tenantId = UserClaims.TenantId(User)!.Value;
        var result = await obligations.RecordAsync(tenantId, UserClaims.UserId(User), Obligation!.ObligationId, isDone, completedOn, note, cancellationToken);
        if (result == RecordEvidenceStatus.InvalidDate)
        {
            ModelState.AddModelError(nameof(CompletedOn), t["DateInFuture"]);
            return Page();
        }
        if (result == RecordEvidenceStatus.NotApplicable) return NotFound();

        TempData[RecordedKey] = true;
        return RedirectToPage(new { culture = Culture, code = Code });
    }

    /// <summary>Loads the obligation (only if it applies to this business) and its history.</summary>
    private async Task<bool> LoadAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return false;

        var all = await obligations.ForTenantAsync(tenantId, cancellationToken: cancellationToken);
        Obligation = all.FirstOrDefault(o => o.ObligationCode == Code);
        if (Obligation is null) return false;

        History = await obligations.HistoryAsync(tenantId, Code, cancellationToken);
        Template = (await policies.ListAsync(tenantId, cancellationToken)).FirstOrDefault(p => p.ObligationCode == Code);
        if (await business.GetAsync(tenantId, cancellationToken) is { } profile)
        {
            HasTraining = (await training.CoursesAsync(profile.JurisdictionCode, cancellationToken)).Any(c => c.ObligationCode == Code);
            HasPosters = (await posters.PostersAsync(profile.JurisdictionCode, cancellationToken)).Any(p => p.ObligationCode == Code);
        }
        return true;
    }

    private IActionResult NotFoundOrSetup() =>
        UserClaims.TenantId(User) is null ? RedirectToPage("/App/Business", new { culture = Culture }) : NotFound();
}
