using Complice.Core.Auth;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.Account;

/// <summary>Signs out: this browser at once, and any other session of the user at its next recheck.</summary>
public class SignOutModel(AuthData auth) : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Index", new { culture = Cultures.Current(HttpContext) });

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true) await auth.EndSessionsAsync(UserClaims.UserId(User), cancellationToken);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Index", new { culture = Cultures.Current(HttpContext) });
    }
}
