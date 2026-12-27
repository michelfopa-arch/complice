using Complice.Core.Privacy;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// The list of requests to see, copy or correct personal information (roadmap #92), beside the incident register: what is
/// open, due soon and late against the 30 days to answer. Québec businesses only, free on every plan, and only the owner
/// sees the list. It follows dates; it never says whether an answer is right.
/// </summary>
public class PrivacyRequestsModel(PrivacyRequestData requests, BusinessData business, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string MessageKey = "PrivacyRequestsMessage";

    [BindProperty] public int? RequestId { get; set; }
    [BindProperty] public string? Reference { get; set; }
    [BindProperty] public string? RequesterKind { get; set; }
    [BindProperty] public string? RequestKind { get; set; }
    [BindProperty] public DateOnly? ReceivedOn { get; set; }
    [BindProperty] public DateOnly? AnsweredOn { get; set; }
    [BindProperty] public string? Answer { get; set; }
    [BindProperty] public string? Notes { get; set; }

    public bool IsOwner => UserClaims.IsOwner(User);
    public IReadOnlyList<PrivacyRequest> Requests { get; private set; } = [];
    public string? Message { get; private set; }
    public string? Error { get; private set; }
    /// <summary>The form that was refused, "save" or "answer": it comes back open, with what was typed.</summary>
    public string? Refused { get; private set; }
    public DateOnly Today => OntarioClock.Today;
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!await LoadAsync(tenantId, cancellationToken)) return NotFound();
        Message = TempData[MessageKey] as string;
        return Page();
    }

    /// <summary>Records a request, or corrects one (<see cref="RequestId"/> set).</summary>
    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var result = await requests.SaveAsync(tenantId, UserClaims.UserId(User), RequestId, Reference, RequesterKind, RequestKind, ReceivedOn, cancellationToken);
        return await AfterAsync(tenantId, result, RequestId is null ? "PrivacyRequestRecorded" : "PrivacyRequestSaved", "save", cancellationToken);
    }

    /// <summary>Records the answer and the note.</summary>
    public async Task<IActionResult> OnPostAnswerAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var result = await requests.AnswerAsync(tenantId, UserClaims.UserId(User), RequestId ?? 0, AnsweredOn, Answer, Notes, cancellationToken);
        return await AfterAsync(tenantId, result, "PrivacyRequestSaved", "answer", cancellationToken);
    }

    public async Task<IActionResult> OnPostDeleteAsync(int requestId, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var deleted = await requests.DeleteAsync(tenantId, UserClaims.UserId(User), requestId, cancellationToken);
        TempData[MessageKey] = t[deleted ? "PrivacyRequestDeleted" : "PrivacyRequestNotFound"].Value;
        return RedirectToPage(new { culture = Culture });
    }

    private async Task<IActionResult> AfterAsync(int tenantId, SavePrivacyRequestResult result, string savedKey, string form, CancellationToken cancellationToken)
    {
        if (result.Status == SavePrivacyRequestStatus.Saved)
        {
            TempData[MessageKey] = t[savedKey].Value;
            return RedirectToPage(null, null, new { culture = Culture }, $"request-{result.PrivacyRequestId}");
        }
        if (!await LoadAsync(tenantId, cancellationToken)) return NotFound();
        Refused = form;
        Error = t[result.Status switch
        {
            SavePrivacyRequestStatus.OwnerRequired => "PrivacyRequestOwnerOnly",
            SavePrivacyRequestStatus.ReferenceRequired => "CaseReferenceRequired",
            SavePrivacyRequestStatus.KindRequired => "PrivacyRequestKindRequired",
            SavePrivacyRequestStatus.AnswerIncomplete => "PrivacyRequestAnswerIncomplete",
            SavePrivacyRequestStatus.NotFound => "PrivacyRequestNotFound",
            _ => "PrivacyRequestDatesInvalid",
        }].Value;
        return Page();
    }

    /// <summary>False for a business outside Québec: the page does not exist there.</summary>
    private async Task<bool> LoadAsync(int tenantId, CancellationToken cancellationToken)
    {
        if ((await business.GetAsync(tenantId, cancellationToken))?.JurisdictionCode != "QC") return false;
        Requests = IsOwner ? await requests.ListAsync(tenantId, UserClaims.UserId(User), cancellationToken) : [];
        return true;
    }
}
