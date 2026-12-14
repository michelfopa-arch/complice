using Complice.Core.Auth;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace Complice.Web.Pages.Account;

/// <summary>
/// Opened from an invitation email. Joining needs a button press (POST), so email scanners that open links
/// cannot use up the invitation. The link proves the email, so joining also signs the person in (AD-11).
/// </summary>
[EnableRateLimiting("signin")]
public class InviteModel(TeamData team) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Token { get; set; }

    public InvitationPreview? Invitation { get; private set; }
    public bool HasOtherBusiness { get; private set; }

    /// <summary>Why an accountant could not take the business on (roadmap #24), else null.</summary>
    public string? AccountantProblem { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(Token)) Invitation = await team.FindAsync(Token, cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(Token)) return Page();
        var result = await team.AcceptAsync(Token, cancellationToken);
        if (result.Status != AcceptStatus.Accepted)
        {
            HasOtherBusiness = result.Status == AcceptStatus.UserHasBusiness;
            AccountantProblem = result.Status switch
            {
                AcceptStatus.ClientLimit => "InviteClientLimit",
                AcceptStatus.HasAccountant => "InviteHasAccountant",
                _ => null,
            };
            return Page();
        }
        await UserClaims.SignInAsync(HttpContext, result.User!, Complice.Core.Admin.SignInMethods.Email);
        return RedirectToPage("/App/Index", new { culture = Cultures.Current(HttpContext) });
    }
}
