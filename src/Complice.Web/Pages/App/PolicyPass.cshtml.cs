using Complice.Core.Billing;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.App;

/// <summary>
/// Roadmap #87, slice H: "Review and adopt, one after another". First the list of what the pass will open, then each
/// policy's own form in turn ("Policy 2 of 5"), then a summary with "send to staff". Stateless: the queue is computed
/// each time (<see cref="GuidedPass"/>) and what was skipped or adopted travels in the address. The owner adopts each
/// policy themself on its form; this page never adopts anything (roadmap #94).
/// </summary>
public class PolicyPassModel(PolicyData policies, BillingData billing, EmployeeData employees) : PageModel
{
    /// <summary>Codes skipped in this pass.</summary>
    [BindProperty(SupportsGet = true)] public string? Skip { get; set; }
    /// <summary>Codes adopted by the owner in this pass.</summary>
    [BindProperty(SupportsGet = true)] public string? Done { get; set; }
    /// <summary>Open the next policy (the summary when none is left).</summary>
    [BindProperty(SupportsGet = true)] public bool Go { get; set; }
    /// <summary>The owner stopped the pass: the summary, even if policies remain.</summary>
    [BindProperty(SupportsGet = true)] public bool End { get; set; }

    public GuidedPass Pass { get; private set; } = new([], [], []);
    /// <summary>Required templates not adopted that the plan does not let the business adopt now (free plan).</summary>
    public IReadOnlyList<PolicySummary> NeedPlan { get; private set; } = [];
    public SendAllSummary SendAll { get; private set; } = new(0, 0);
    public bool IsSummary { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var list = await policies.ListAsync(tenantId, cancellationToken);
        Pass = GuidedPass.Of(list, GuidedPass.Parse(Skip), GuidedPass.Parse(Done));
        if (Go && !End && Pass.Next is { } next)
            return RedirectToPage("/App/Policy", new { culture = Culture, code = next.TemplateCode, pass = true, skip = Pass.SkipValue, done = Pass.DoneValue });

        IsSummary = Go || End || Pass.Adopted.Count > 0 || Pass.Skipped.Count > 0;
        NeedPlan = list.Where(p => !p.IsOwn && p.IsRequiredToAdopt && !p.CanAdopt).ToList();
        if (IsSummary && Pass.Adopted.Count > 0 && (await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures == true)
            SendAll = SendAllSummary.Of(await employees.PeopleToSignAsync(tenantId, cancellationToken));
        return Page();
    }
}
