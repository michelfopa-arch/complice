using System.Security.Claims;
using Complice.Core.Account;
using Complice.Core.Auth;
using Complice.Core.Billing;
using Complice.Web.Auth;
using Complice.Web.Billing;
using Complice.Web.Legal;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// The accountant plan (roadmap #24): an accountant starts a practice, subscribes once for up to 25 client businesses,
/// sets clients up or is invited by them, and switches between them. Works with or without a business of one's own.
/// </summary>
public class ClientsModel(
    PracticeData practices, AuthData auth, BillingData billing, StripeBilling stripe, IStringLocalizer<SharedResource> t, ILogger<ClientsModel> logger) : PageModel
{
    public const string MessageKey = "ClientsMessage";

    [BindProperty] public string? PracticeName { get; set; }
    [BindProperty] public string? ConfirmName { get; set; }

    public Practice? Practice { get; private set; }
    public IReadOnlyList<PracticeClient> Clients { get; private set; } = [];
    /// <summary>Never for the owners of the operator's test businesses (roadmap item 116).</summary>
    public bool PaymentsReady => stripe.IsConfigured && !IsTestOwner;
    public bool IsTestOwner => Complice.Core.Admin.TestBusinesses.IsOwnerEmail(User.FindFirstValue(ClaimTypes.Email));
    public bool JustPaid { get; private set; }
    public string? Message { get; private set; }
    public string? Error { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(bool done, CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (done && PaymentsReady && Practice?.StripeCustomerId is { } customerId)
        {
            try
            {
                await stripe.SyncPracticeAsync(Practice.PracticeId, customerId, cancellationToken);
                await LoadAsync(cancellationToken);
            }
            catch (Stripe.StripeException ex)
            {
                logger.LogWarning(ex, "Could not read the practice subscription back from Stripe; the webhook will bring it.");
            }
            JustPaid = true;
        }
        Message = TempData[MessageKey] as string;
        return Page();
    }

    /// <summary>Starts the practice, or renames it.</summary>
    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        var name = PracticeName?.Trim() ?? "";
        if (name.Length == 0)
        {
            ModelState.AddModelError(nameof(PracticeName), t["PracticeNameRequired"]);
            await LoadAsync(cancellationToken);
            return Page();
        }
        var isNew = await practices.GetAsync(UserClaims.UserId(User), cancellationToken) is null;
        await practices.SaveAsync(UserClaims.UserId(User), name, cancellationToken);
        await RefreshSignInAsync(cancellationToken);  // the menu shows Clients from now on
        return Back(isNew ? "PracticeStarted" : "PracticeRenamed");
    }

    /// <summary>Opens a client, or the user's own business when <paramref name="tenantId"/> is empty.</summary>
    public async Task<IActionResult> OnPostOpenAsync(int? tenantId, CancellationToken cancellationToken)
    {
        var user = await practices.OpenAsync(UserClaims.UserId(User), tenantId, cancellationToken);
        if (user is null) return Back("PracticeNotClient");
        await UserClaims.SignInAsync(HttpContext, user);
        return user.TenantId is null
            ? RedirectToPage("/App/Clients", new { culture = Culture })
            : RedirectToPage("/App/Index", new { culture = Culture });
    }

    /// <summary>Stops working on a client; one with no owner yet is closed, confirmed by typing its name.</summary>
    public async Task<IActionResult> OnPostRemoveAsync(int tenantId, CancellationToken cancellationToken)
    {
        var status = await practices.RemoveClientAsync(UserClaims.UserId(User), tenantId, ConfirmName, AccountData.ClosedKeepDays, cancellationToken);
        if (status == RemoveClientStatus.NameMismatch)
        {
            Error = t["PracticeRemoveNameMismatch"].Value;
            await LoadAsync(cancellationToken);
            return Page();
        }
        await RefreshSignInAsync(cancellationToken);  // the removed client may have been the one open
        return Back(status switch
        {
            RemoveClientStatus.Removed => "PracticeClientRemoved",
            RemoveClientStatus.Closed => "PracticeClientClosed",
            _ => "PracticeNotClient",
        });
    }

    /// <summary>The purchase terms checkbox of the subscribe form; invalid after it was left empty.</summary>
    public PurchaseTermsBox TermsBox { get; private set; } = new("terms-practice");

    public async Task<IActionResult> OnPostSubscribeAsync(string? interval, bool acceptTerms, CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (Practice is null || !PaymentsReady) return RedirectToPage(new { culture = Culture });
        if (Practice.IsSubscribed) return await OnPostPortalAsync(cancellationToken);
        interval = BillingIntervals.IsKnown(interval) ? interval! : BillingIntervals.Month;
        if (!await billing.AcceptPracticeTermsAsync(
            Practice.PracticeId, UserClaims.UserId(User), acceptTerms, $"{Practices.PlanCode}_{interval}", LegalInfo.TermsVersion, Culture, cancellationToken))
        {
            // No Checkout without the box ticked: the page again with the error (works without JavaScript).
            TermsBox = TermsBox with { Invalid = true };
            Error = t["PurchaseTermsRequired"].Value;
            return Page();
        }
        var url = await stripe.PracticeCheckoutUrlAsync(
            Practice, RequestJurisdiction.Get(HttpContext), interval, User.FindFirstValue(ClaimTypes.Email) ?? "", Culture, ReturnUrl(), cancellationToken);
        return Redirect(url);
    }

    public async Task<IActionResult> OnPostPortalAsync(CancellationToken cancellationToken)
    {
        var practice = await practices.GetAsync(UserClaims.UserId(User), cancellationToken);
        if (!PaymentsReady || practice?.StripeCustomerId is not { } customerId) return RedirectToPage(new { culture = Culture });
        return Redirect(await stripe.PortalUrlAsync(customerId, ReturnUrl(), cancellationToken, practice: true));
    }

    private string ReturnUrl() => $"{Request.Scheme}://{Request.Host}/{Culture}/app/clients";

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var userId = UserClaims.UserId(User);
        Practice = await practices.GetAsync(userId, cancellationToken);
        Clients = Practice is null ? [] : await practices.ListClientsAsync(userId, cancellationToken);
        PracticeName ??= Practice?.Name;
    }

    private async Task RefreshSignInAsync(CancellationToken cancellationToken)
    {
        if (await auth.GetUserAsync(UserClaims.UserId(User), cancellationToken) is { } user) await UserClaims.SignInAsync(HttpContext, user);
    }

    private IActionResult Back(string messageKey)
    {
        TempData[MessageKey] = t[messageKey].Value;
        return RedirectToPage(new { culture = Culture });
    }
}
