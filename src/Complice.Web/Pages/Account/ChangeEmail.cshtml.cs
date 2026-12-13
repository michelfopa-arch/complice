using Complice.Core.Account;
using Complice.Core.Auth;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.Account;

/// <summary>
/// Opened from the link sent to a new email address (roadmap #13). The change needs a button press (POST), so email
/// scanners that open links cannot confirm it. The link proves the new mailbox; the old address is told afterwards.
/// </summary>
[EnableRateLimiting("signing")]
public class ChangeEmailModel(AccountData account, AuthData auth, Complice.Core.Email.OutboxSignal outbox, IStringLocalizer<SharedResource> t) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Token { get; set; }

    public EmailChangePreview? Change { get; private set; }
    public EmailChangeConfirmStatus? Result { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(Token)) Change = await account.FindEmailChangeAsync(Token, cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(Token) || await account.FindEmailChangeAsync(Token, cancellationToken) is not { } change)
        {
            Result = EmailChangeConfirmStatus.Invalid;
            return Page();
        }

        var notice = AccountEmails.ChangedNotice(t, change.Culture, change.OldEmail, change.NewEmail);
        var (status, userId) = await account.ConfirmEmailChangeAsync(Token, notice, cancellationToken, RequestJurisdiction.Get(HttpContext));
        Result = status;
        Change = change;
        if (status != EmailChangeConfirmStatus.Changed) return Page();

        outbox.Notify();
        // Already signed in as this user: show the new address at once rather than within a minute.
        if (User.Identity?.IsAuthenticated == true && UserClaims.UserId(User) == userId
            && await auth.GetUserAsync(userId!.Value, cancellationToken) is { } user)
        {
            await UserClaims.SignInAsync(HttpContext, user);
        }
        return Page();
    }
}
