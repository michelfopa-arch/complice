using Complice.Core.Auth;
using Complice.Core.Email;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.Account;

[EnableRateLimiting("signin")]
public class SignInModel(
    AuthData auth, OutboxSignal outbox, IStringLocalizer<SharedResource> t,
    IWebHostEnvironment environment, ILogger<SignInModel> logger, SignInProviders providers) : PageModel
{
    public const string EmailKey = "SignInEmail";

    /// <summary>Development only: the code, so the next page can show it (emails stay on disk locally).</summary>
    public const string DevCodeKey = "SignInDevCode";

    [BindProperty] public string? Email { get; set; }
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    /// <summary>Reached from a "Try free" button (roadmap #91): the same sign-in, headed as the start of the free trial.</summary>
    [BindProperty(SupportsGet = true)] public bool Trial { get; set; }

    /// <summary>After a "Continue with" round trip that did not sign in: <see cref="ExternalSignIn.Unverified"/> or <see cref="ExternalSignIn.Failed"/>.</summary>
    [BindProperty(SupportsGet = true)] public string? External { get; set; }

    /// <summary>The "Continue with" buttons: only the providers whose client id and secret are configured.</summary>
    public IReadOnlyList<string> Providers => providers.Enabled;

    public void OnGet() { }

    /// <summary>"Continue with Google / Microsoft": off to the provider; the language, province and return address come back in the protected state.</summary>
    public IActionResult OnPostExternal(string? provider)
    {
        if (!providers.IsEnabled(provider)) return RedirectToPage("/Account/SignIn", new { culture = Cultures.Current(HttpContext), returnUrl = ReturnUrl, trial = Trial ? true : (bool?)null });
        return Challenge(ExternalSignIn.ChallengeProperties(HttpContext, ReturnUrl), provider!);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!LoginCodes.TryNormalizeEmail(Email, out var email))
        {
            ModelState.AddModelError(nameof(Email), t["InvalidEmail"]);
            return Page();
        }

        var language = Cultures.Current(HttpContext);
        var code = LoginCodes.GenerateCode();
        var token = LoginCodes.GenerateLinkToken();
        var link = Url.Page("/Account/Confirm", pageHandler: null, values: new { culture = language, token }, protocol: Request.Scheme)!;

        var result = await auth.CreateLoginCodeAsync(email, code, token, language, SignInEmail.Build(t, email, code, link, RequestJurisdiction.Get(HttpContext)), cancellationToken, RequestJurisdiction.Get(HttpContext));
        if (result == CreateCodeResult.RateLimited)
        {
            ModelState.AddModelError(nameof(Email), t["RateLimited"]);
            return Page();
        }

        outbox.Notify();
        if (environment.IsDevelopment())
        {
            logger.LogWarning("DEVELOPMENT sign-in code for {Email}: {Code}", email, code);
            TempData[DevCodeKey] = code;
        }

        TempData[EmailKey] = email;
        return RedirectToPage("/Account/Verify", new { culture = language, returnUrl = ReturnUrl });
    }
}
