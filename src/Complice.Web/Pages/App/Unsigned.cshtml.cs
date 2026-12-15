using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.App;

/// <summary>
/// "Who has not signed" (QT-03, QT-07): a read-only list an owner can show an inspector, one line per person with the
/// policies they still have to sign, open. It sends nothing; sending stays on "Signatures by person" (/app/signatures),
/// which reads the same data (tenant.PendingSignature_ByPerson).
/// </summary>
public class UnsignedModel(BusinessData business, EmployeeData employees, PolicyData policies) : PageModel
{
    public IReadOnlyList<PersonToSign> People { get; private set; } = [];
    public SignatureSummary Summary { get; private set; } = new(0, 0);
    /// <summary>The template code of each policy in force, to link a pending policy to its page.</summary>
    public IReadOnlyDictionary<int, string> Codes { get; private set; } = new Dictionary<int, string>();
    public bool HasEmployees { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await business.GetAsync(tenantId, cancellationToken) is null) return NotFound();
        People = await employees.PeopleToSignAsync(tenantId, cancellationToken);
        Summary = await employees.SummaryAsync(tenantId, cancellationToken);
        HasEmployees = (await employees.ListAsync(tenantId, cancellationToken: cancellationToken)).Count > 0;
        Codes = (await policies.InForceAsync(tenantId, cancellationToken))
            .Where(p => p.AdoptedPolicyId is not null)
            .ToDictionary(p => p.AdoptedPolicyId!.Value, p => p.TemplateCode);
        return Page();
    }

    /// <summary>The short status of one person: when a link last reached them, or that none was sent.</summary>
    public (string Key, DateTime? Utc) Status(PersonToSign person) =>
        person.LastEmailedUtc is { } emailed && (person.LastShownUtc is null || emailed >= person.LastShownUtc)
            ? ("PersonEmailedOn", emailed)
            : person.LastShownUtc is { } shown ? ("LinkCreatedOn", shown) : ("UnsignedNotSent", null);
}
