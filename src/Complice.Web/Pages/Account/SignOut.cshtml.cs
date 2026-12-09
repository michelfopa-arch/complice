using Complice.Web.Localization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.Account;

public class SignOutModel : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Index", new { culture = Cultures.Current(HttpContext) });

    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Index", new { culture = Cultures.Current(HttpContext) });
    }
}
