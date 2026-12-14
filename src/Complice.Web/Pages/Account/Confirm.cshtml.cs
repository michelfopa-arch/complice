using Complice.Core.Auth;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace Complice.Web.Pages.Account;

/// <summary>
/// Opened from the emailed link. Signing in needs a button press (POST), so email scanners
/// that open links automatically cannot use up the code (AD-11).
/// </summary>
[EnableRateLimiting("signin")]
public class ConfirmModel(AuthData auth) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Token { get; set; }

    public bool Expired { get; private set; }

    public void OnGet() => Expired = string.IsNullOrEmpty(Token);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(Token))
        {
            Expired = true;
            return Page();
        }

        var result = await auth.VerifyLinkAsync(Token, cancellationToken);
        if (result.Status != VerifyStatus.Success)
        {
            Expired = true;
            return Page();
        }

        await UserClaims.SignInAsync(HttpContext, result.User!, Complice.Core.Admin.SignInMethods.Email);
        return RedirectToPage("/App/Index", new { culture = Cultures.Current(HttpContext) });
    }
}
