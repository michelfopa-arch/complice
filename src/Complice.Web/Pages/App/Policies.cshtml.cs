using Complice.Core.Billing;
using Complice.Core.Policies;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.App;

/// <summary>The policy templates of the business's province, which ones it adopted, and its own policies (roadmap #40).</summary>
public class PoliciesModel(PolicyData policies, BillingData billing, Complice.Core.Employees.EmployeeData employees) : PageModel
{
    public const string MessageKey = "PoliciesMessage";

    public IReadOnlyList<PolicySummary> Policies { get; private set; } = [];
    public IReadOnlyList<OwnPolicySummary> OwnPolicies { get; private set; } = [];
    /// <summary>A paid plan or the trial: own policies can be added.</summary>
    public bool HasPaidFeatures { get; private set; }
    /// <summary>Who has anything to sign, for "Send all unsigned policies" (roadmap #87).</summary>
    public SendAllSummary SendAll { get; private set; } = new(0, 0);
    /// <summary>Roadmap #87, slice H: how many templates the guided pass would open (<see cref="GuidedPass.Queue"/>).</summary>
    public int PassCount => GuidedPass.Queue(Policies).Count;
    public string? Message { get; private set; }
    /// <summary>QA pre-pilot m-08: the business was just renamed; said here once.</summary>
    public bool Renamed { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    /// <summary>Quality loop round 2 (UI): "?start=true", from the checklist and the trial welcome email. Before any
    /// policy is adopted, it opens the "Start here" policy's form directly instead of this list.</summary>
    [BindProperty(SupportsGet = true)] public bool Start { get; set; }

    /// <summary>Simplify review 2026-12-16 (change 6): required policies first; before any is adopted, the first one
    /// that can be adopted is "Start here". Null once one is adopted. Round 7: never a template the owner said their own
    /// policy covers.</summary>
    public static string? StartHere(IEnumerable<PolicySummary> policies) => PolicyList.StartHere(policies);

    /// <summary>The cards' order (<see cref="PolicyList.Ordered"/>).</summary>
    public static IReadOnlyList<PolicySummary> Ordered(IEnumerable<PolicySummary> policies) => PolicyList.Ordered(policies);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        Policies = await policies.ListAsync(tenantId, cancellationToken);
        if (Start && StartHere(Policies) is { } code) return RedirectToPage("/App/Policy", new { culture = Culture, code });
        OwnPolicies = await policies.ListOwnAsync(tenantId, cancellationToken);
        HasPaidFeatures = (await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures == true;
        if (HasPaidFeatures) SendAll = SendAllSummary.Of(await employees.PeopleToSignAsync(tenantId, cancellationToken));
        Message = TempData[MessageKey] as string;
        Renamed = TempData[BusinessModel.RenamedKey] is true;
        return Page();
    }
}
