using Complice.Core.News;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace Complice.Web.Pages.News;

/// <summary>
/// Unsubscribe from the newsletter. The link in each email opens this page with one button; mail apps that support
/// one-click unsubscribe (RFC 8058) post to the same address without a form, hence no antiforgery token:
/// the 256-bit token in the address is the proof, and the only thing it can do is stop the emails.
/// </summary>
[IgnoreAntiforgeryToken]
[EnableRateLimiting("tools")]
public class UnsubscribeModel(NewsletterData newsletter) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public NewsletterSubscriber? Subscriber { get; private set; }
    public bool Done { get; private set; }
    public string MaskedEmail => Mask(Subscriber?.Email ?? "");

    public async Task OnGetAsync(string token, CancellationToken cancellationToken) =>
        Subscriber = await newsletter.GetByTokenAsync(token, cancellationToken);

    public async Task<IActionResult> OnPostAsync(string token, CancellationToken cancellationToken)
    {
        Done = await newsletter.UnsubscribeAsync(token, cancellationToken);
        Subscriber = Done ? await newsletter.GetByTokenAsync(token, cancellationToken) : null;
        return Page();
    }

    /// <summary>"sophie@example.com" → "s•••@example.com": enough to recognize, not to read off a shared screen.</summary>
    public static string Mask(string email)
    {
        var at = email.IndexOf('@');
        return at <= 0 ? email : $"{email[0]}•••{email[at..]}";
    }
}
