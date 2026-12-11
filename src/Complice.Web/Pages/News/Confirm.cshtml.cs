using Complice.Core.News;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace Complice.Web.Pages.News;

/// <summary>Newsletter sign-up, step 2 of 2: the person opens the emailed link and presses the button.</summary>
[EnableRateLimiting("tools")]
public class ConfirmModel(NewsletterData newsletter) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public ConfirmOutcome? Outcome { get; private set; }

    public void OnGet(string token) { }

    public async Task OnPostAsync(string token, CancellationToken cancellationToken) =>
        Outcome = await newsletter.ConfirmAsync(token, cancellationToken);
}
