using Complice.Core.Auth;
using Complice.Core.News;
using Complice.Web.Localization;
using Complice.Web.News;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.News;

/// <summary>
/// Newsletter sign-up, step 1 of 2: records the request and emails a confirmation link (double opt-in).
/// The answer is the same whether the address is new, waiting or already subscribed.
/// </summary>
[EnableRateLimiting("newsletter")]
public class SubscribeModel(NewsletterSignup signup, NewsletterOptions options, IStringLocalizer<SharedResource> t) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public bool Sent { get; private set; }
    public string? Error { get; private set; }

    [BindProperty] public string? Email { get; set; }

    /// <summary>Hidden from people; a value means a bot filled in the form.</summary>
    [BindProperty] public string? Website { get; set; }

    public IActionResult OnGet(bool sent = false)
    {
        if (!options.IsReady) return NotFound();
        Sent = sent;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!options.IsReady) return NotFound();
        if (!string.IsNullOrEmpty(Website)) return RedirectToPage(new { culture = Culture, sent = true });

        if (!LoginCodes.TryNormalizeEmail(Email, out var email))
        {
            Error = t["InvalidEmail"];
            return Page();
        }

        await signup.RequestAsync(HttpContext, email, t["NlConsent"], cancellationToken);
        return RedirectToPage(new { culture = Culture, sent = true });
    }
}
