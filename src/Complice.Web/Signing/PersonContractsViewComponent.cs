using Complice.Core.Contracts;
using Complice.Web.Auth;
using Microsoft.AspNetCore.Mvc;

namespace Complice.Web.Signing;

/// <summary>The contracts one person signs (roadmap #102), on their page: status, and the copy to download.</summary>
public class PersonContractsViewComponent(ContractData contracts) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(int employeeId)
    {
        if (UserClaims.TenantId(HttpContext.User) is not { } tenantId) return Content("");
        var copies = await contracts.CopiesAsync(tenantId, employeeId: employeeId, cancellationToken: HttpContext.RequestAborted);
        return copies.Count == 0 ? Content("") : View(copies);
    }
}
