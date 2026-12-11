using Complice.Core.Auth;
using Complice.Core.Email;
using Complice.Core.Jurisdictions;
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
public class SubscribeModel(
    NewsletterData newsletter, NewsletterOptions options, JurisdictionOptions jurisdictions, OutboxSignal outbox,
    IStringLocalizer<SharedResource> t, ILogger<SubscribeModel> logger) : PageModel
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

        var jurisdiction = RequestJurisdiction.Get(HttpContext);
        var siteUrl = jurisdictions.BaseUrls.TryGetValue(jurisdiction, out var baseUrl)
            ? $"{baseUrl.TrimEnd('/')}/{Culture}/news"
            : $"{Request.Scheme}://{Request.Host}/{Culture}/news";
        var token = NewsletterData.NewToken();
        // Built by hand: routing lowercases URLs, and the token is case-sensitive.
        var confirmUrl = $"{Request.Scheme}://{Request.Host}/{Culture}/news/confirm/{token}";
        var message = NewsletterEmails.Confirmation(t, options, Culture, email, confirmUrl, siteUrl);

        var outcome = await newsletter.RequestAsync(email, jurisdiction, Culture, t["NlConsent"], token, message, cancellationToken);
        if (outcome == SubscribeOutcome.Queued) outbox.Notify();
        logger.LogInformation("Newsletter request: {Outcome}.", outcome);
        return RedirectToPage(new { culture = Culture, sent = true });
    }
}
