using Complice.Core.Billing;
using Complice.Core.Complaints;
using Complice.Core.Guides;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// The harassment complaint kit (roadmap #25; Québec content on the Québec site, roadmap #70): the steps and timelines for everyone, the printable forms and the case
/// tracker on paid plans and the trial. Cases hold a reference and dates only, and only the owner sees them.
/// </summary>
public class ComplaintsModel(ComplaintData complaints, BillingData billing, GuideLibrary guides, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string MessageKey = "ComplaintsMessage";
    /// <summary>The province of the site: the Québec site shows the Québec kit (roadmap #70), never the Ontario domain.</summary>
    public string Jurisdiction => RequestJurisdiction.Get(HttpContext);
    public bool IsQuebec => Jurisdiction == "QC";

    [BindProperty] public int? CaseId { get; set; }
    [BindProperty] public string? Reference { get; set; }
    [BindProperty] public DateOnly? ReceivedOn { get; set; }
    [BindProperty] public string? InvestigatorKind { get; set; }
    [BindProperty] public DateOnly? InvestigationStartedOn { get; set; }
    [BindProperty] public DateOnly? InvestigationEndedOn { get; set; }
    [BindProperty] public DateOnly? ResultsSentOn { get; set; }

    public GuideText? Guide { get; private set; }
    public IReadOnlyList<GuideSource> Sources { get; private set; } = [];
    public bool HasPaidFeatures { get; private set; }
    public bool IsOwner => UserClaims.IsOwner(User);
    public IReadOnlyList<ComplaintCase> Cases { get; private set; } = [];
    public string? Message { get; private set; }
    public string? Error { get; private set; }
    public DateOnly Today => OntarioClock.Today;
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        await LoadAsync(tenantId, cancellationToken);
        ReceivedOn = Today;
        Message = TempData[MessageKey] as string;
        return Page();
    }

    /// <summary>Opens a case, or saves the dates of one (<see cref="CaseId"/> set).</summary>
    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (ReceivedOn is not { } received)
        {
            Error = t["CaseDatesInvalid"].Value;
            await LoadAsync(tenantId, cancellationToken);
            return Page();
        }
        var input = new ComplaintCaseInput(Reference ?? "", received, InvestigatorKind, InvestigationStartedOn, InvestigationEndedOn, ResultsSentOn);
        var result = await complaints.SaveAsync(tenantId, UserClaims.UserId(User), CaseId, input, cancellationToken);
        switch (result.Status)
        {
            case SaveCaseStatus.Saved:
                TempData[MessageKey] = t[CaseId is null ? "CaseOpened" : "CaseSaved", Reference!.Trim()].Value;
                return RedirectToPage(null, null, new { culture = Culture }, $"case-{result.ComplaintCaseId}");
            case SaveCaseStatus.PlanRequired:
                TempData[BillingModel.MessageKey] = t["PlanRequiredComplaints"].Value;
                return RedirectToPage("/App/Billing", new { culture = Culture });
            default:
                Error = t[result.Status switch
                {
                    SaveCaseStatus.OwnerRequired => "CaseOwnerOnly",
                    SaveCaseStatus.ReferenceRequired => "CaseReferenceRequired",
                    SaveCaseStatus.NotFound => "CaseNotFound",
                    _ => "CaseDatesInvalid",
                }].Value;
                await LoadAsync(tenantId, cancellationToken);
                return Page();
        }
    }

    public async Task<IActionResult> OnPostDeleteAsync(int caseId, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var deleted = await complaints.DeleteAsync(tenantId, UserClaims.UserId(User), caseId, cancellationToken);
        TempData[MessageKey] = t[deleted ? "CaseDeleted" : "CaseNotFound"].Value;
        return RedirectToPage(new { culture = Culture });
    }

    private async Task LoadAsync(int tenantId, CancellationToken cancellationToken)
    {
        var guide = guides.Find(Complaints.GuideSlugFor(Jurisdiction), Jurisdiction);
        Guide = guide?.Text(Culture);
        Sources = guide?.Sources ?? [];
        HasPaidFeatures = (await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures == true;
        Cases = IsOwner ? await complaints.ListAsync(tenantId, UserClaims.UserId(User), cancellationToken) : [];
    }
}
