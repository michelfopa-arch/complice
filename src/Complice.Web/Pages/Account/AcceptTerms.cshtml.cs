using Complice.Core.Legal;
using Complice.Web.Auth;
using Complice.Web.Legal;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.Account;

/// <summary>
/// Director decision 2026-12-16: the terms of use are accepted before using the app, once per version. Four short points,
/// then a required box; the acceptance is recorded (auth.TermsAcceptance) and the person goes on to the page they asked
/// for. Reached through <see cref="TermsGate"/>: a new owner right after their first sign-in, anyone else once after the
/// terms change. Signed-in people only (Program.cs).
/// </summary>
public class AcceptTermsModel(TermsAcceptanceData terms) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    /// <summary>The box "I accept the terms of use" (name acceptTerms, as before a purchase).</summary>
    [BindProperty(Name = "acceptTerms")] public bool AcceptTerms { get; set; }

    /// <summary>The form came back without the box ticked.</summary>
    public bool Invalid { get; private set; }

    /// <summary>The person already used the app (they have a business): the page says the terms were updated.</summary>
    public bool Updated { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await terms.HasAcceptedAsync(UserClaims.UserId(User), LegalInfo.TermsVersion, cancellationToken)) return Next();
        Updated = UserClaims.TenantId(User) is not null;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!AcceptTerms)
        {
            Invalid = true;
            Updated = UserClaims.TenantId(User) is not null;
            return Page();
        }

        await terms.RecordAsync(UserClaims.UserId(User), LegalInfo.TermsVersion, Cultures.Current(HttpContext),
            RequestJurisdiction.Get(HttpContext), cancellationToken);
        return Next();
    }

    private IActionResult Next() => Url.IsLocalUrl(ReturnUrl)
        ? LocalRedirect(ReturnUrl)
        : RedirectToPage("/App/Index", new { culture = Cultures.Current(HttpContext) });
}
