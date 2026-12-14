using Complice.Core.Auth;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.Account;

[EnableRateLimiting("signin")]
public class VerifyModel(AuthData auth, IStringLocalizer<SharedResource> t, IWebHostEnvironment environment) : PageModel
{
    [BindProperty] public string? Code { get; set; }
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public string Email { get; private set; } = "";

    /// <summary>The code, shown on the page when the app runs on a developer laptop. Never set in production.</summary>
    public string? DevCode { get; private set; }

    public IActionResult OnGet()
    {
        if (TempData.Peek(SignInModel.EmailKey) is not string email) return RedirectToSignIn();
        Email = email;
        if (environment.IsDevelopment()) DevCode = TempData.Peek(SignInModel.DevCodeKey) as string;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (TempData.Peek(SignInModel.EmailKey) is not string email) return RedirectToSignIn();
        Email = email;

        var code = new string((Code ?? "").Where(char.IsDigit).ToArray());
        if (code.Length != 6)
        {
            ModelState.AddModelError(nameof(Code), t["CodeInvalid"]);
            return Page();
        }

        var result = await auth.VerifyCodeAsync(email, code, cancellationToken);
        switch (result.Status)
        {
            case VerifyStatus.Success:
                TempData.Remove(SignInModel.EmailKey);
                TempData.Remove(SignInModel.DevCodeKey);
                await UserClaims.SignInAsync(HttpContext, result.User!, Complice.Core.Admin.SignInMethods.Email);
                return Url.IsLocalUrl(ReturnUrl)
                    ? LocalRedirect(ReturnUrl)
                    : RedirectToPage("/App/Index", new { culture = Cultures.Current(HttpContext) });
            case VerifyStatus.Invalid:
                ModelState.AddModelError(nameof(Code), t["CodeInvalid"]);
                return Page();
            case VerifyStatus.Locked:
                ModelState.AddModelError(nameof(Code), t["CodeLocked"]);
                return Page();
            default:
                ModelState.AddModelError(nameof(Code), t["CodeExpired"]);
                return Page();
        }
    }

    private IActionResult RedirectToSignIn() =>
        RedirectToPage("/Account/SignIn", new { culture = Cultures.Current(HttpContext), returnUrl = ReturnUrl });
}
