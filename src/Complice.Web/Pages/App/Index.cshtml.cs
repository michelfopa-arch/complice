using System.Security.Claims;
using Complice.Web.Auth;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.App;

/// <summary>Owner dashboard. Placeholder until onboarding and obligations are built.</summary>
public class IndexModel : PageModel
{
    public string Email { get; private set; } = "";
    public bool HasBusiness { get; private set; }

    public void OnGet()
    {
        Email = User.FindFirstValue(ClaimTypes.Email) ?? "";
        HasBusiness = UserClaims.TenantId(User) is not null;
    }
}
