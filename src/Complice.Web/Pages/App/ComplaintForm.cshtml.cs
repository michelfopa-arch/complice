using Complice.Core.Billing;
using Complice.Core.Complaints;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// A printable fill-in form of the harassment complaint kit (roadmap #25), in the page's language. With ?caseId the
/// owner gets the case reference and dates filled in; names and details are written by hand and never stored.
/// </summary>
public class ComplaintFormModel(ComplaintData complaints, BusinessData business, BillingData billing, IStringLocalizer<SharedResource> t) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Code { get; set; }
    [BindProperty(SupportsGet = true)] public int? CaseId { get; set; }

    public string BusinessName { get; private set; } = "";
    public ComplaintCase? Case { get; private set; }
    public IReadOnlyList<ComplaintCase> Cases { get; private set; } = [];
    public string Culture => Cultures.Current(HttpContext);
    public string Jurisdiction => RequestJurisdiction.Get(HttpContext);
    public bool IsQuebec => Jurisdiction == "QC";

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!Complaints.IsForm(Code, Jurisdiction)) return NotFound();
        if ((await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures != true)
        {
            TempData[ComplaintsModel.MessageKey] = t["ComplaintsPaidOnly"].Value;
            return RedirectToPage("/App/Complaints", new { culture = Culture });
        }
        BusinessName = (await business.GetAsync(tenantId, cancellationToken))?.LegalName ?? "";
        Cases = await complaints.ListAsync(tenantId, UserClaims.UserId(User), cancellationToken);  // empty unless owner
        Case = CaseId is { } id ? Cases.FirstOrDefault(c => c.ComplaintCaseId == id) : null;
        return Page();
    }

    /// <summary>A value to print, or an empty line to write on.</summary>
    public string? Reference => Case?.Reference;
    public string? Received => Case?.ReceivedOn.ToLongText();
    public string? Ended => Case?.InvestigationEndedOn?.ToLongText();
    public string? Sent => Case?.ResultsSentOn?.ToLongText();
    public string? KeepUntil => Case?.KeepUntilQuebec?.ToLongText();
}
