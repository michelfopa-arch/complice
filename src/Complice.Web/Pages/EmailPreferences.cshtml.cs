using Complice.Core.Account;
using Complice.Web.Localization;
using Complice.Web.Pages.News;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace Complice.Web.Pages;

/// <summary>
/// The "stop these emails" link of every weekly reminder (roadmap #14). Mail apps that support one-click unsubscribe
/// (RFC 8058) post to the same address without a form, hence no antiforgery token: the token in the address is the
/// proof, and the only thing it can do is turn the reminder off. Turning it back on needs signing in.
/// </summary>
[IgnoreAntiforgeryToken]
[EnableRateLimiting("tools")]
public class EmailPreferencesModel(AccountData account) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public EmailPrefs? Prefs { get; private set; }
    public bool Done { get; private set; }
    public string MaskedEmail => UnsubscribeModel.Mask(Prefs?.Email ?? "");

    public async Task OnGetAsync(string token, CancellationToken cancellationToken) =>
        Prefs = await account.GetEmailPrefsAsync(token, cancellationToken);

    public async Task<IActionResult> OnPostAsync(string token, CancellationToken cancellationToken)
    {
        Done = await account.UnsubscribeRemindersAsync(token, cancellationToken);
        Prefs = Done ? await account.GetEmailPrefsAsync(token, cancellationToken) : null;
        return Page();
    }
}
