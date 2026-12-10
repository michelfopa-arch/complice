using System.Security.Claims;
using Complice.Core.Employees;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.App;

/// <summary>Owner dashboard: the business, its progress and its obligations. Sends a user without a business to the setup first.</summary>
public class IndexModel(BusinessData business, ObligationData obligations, EmployeeData employees) : PageModel
{
    public string Email { get; private set; } = "";
    public BusinessProfile? Business { get; private set; }
    public IReadOnlyList<Obligation> Obligations { get; private set; } = [];
    public bool JustSaved { get; private set; }
    public SignatureSummary Signatures { get; private set; } = new(0, 0);
    public string Culture => Cultures.Current(HttpContext);

    public int DoneCount => Obligations.Count(o => o.IsDone);
    public int PercentDone => Obligations.Count == 0 ? 0 : DoneCount * 100 / Obligations.Count;

    /// <summary>The soonest review among obligations that are done and reviewed regularly.</summary>
    public Obligation? NextReview => Obligations
        .Where(o => o.IsDone && o.NextReviewOn is not null)
        .MinBy(o => o.NextReviewOn);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId)
        {
            return RedirectToPage("/App/Business", new { culture = Culture });
        }

        Business = await business.GetAsync(tenantId, cancellationToken);
        if (Business is null) return NotFound();

        if (Business.AllEmployeesInJurisdiction)
        {
            Obligations = await obligations.ForTenantAsync(tenantId, cancellationToken: cancellationToken);
            Signatures = await employees.SummaryAsync(tenantId, cancellationToken);
        }

        Email = User.FindFirstValue(ClaimTypes.Email) ?? "";
        JustSaved = TempData[BusinessModel.SavedKey] is true;
        return Page();
    }
}
