using System.Security.Claims;
using System.Text.Json;
using Complice.Core.Account;
using Complice.Core.Auth;
using Complice.Core.Billing;
using Complice.Core.Email;
using Complice.Core.News;
using Complice.Core.Tenants;
using Complice.Web.Account;
using Complice.Web.Auth;
using Complice.Web.Billing;
using Complice.Web.Localization;
using Complice.Web.News;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// The user's own controls (roadmap #13): change the sign-in email, download the data, delete the account
/// or, for the owner, close the business. Works with or without a business.
/// </summary>
public class AccountModel(
    AccountData account, AuthData auth, BusinessData business, BillingData billing, StripeBilling stripe, BusinessExport export, PracticeData practices,
    NewsletterData newsletter, NewsletterSignup newsletterSignup, NewsletterOptions newsletterOptions,
    Complice.Core.Storage.IFileStore files, OutboxSignal outbox, IStringLocalizer<SharedResource> t, ILogger<AccountModel> logger) : PageModel
{
    public const string MessageKey = "AccountMessage";

    [BindProperty] public string? NewEmail { get; set; }
    [BindProperty] public string? ConfirmName { get; set; }
    [BindProperty] public bool ConfirmDelete { get; set; }

    public AccountExport? Me { get; private set; }
    public string? BusinessName { get; private set; }
    public bool IsOwner => UserClaims.IsOwner(User);
    public bool HasBusiness => UserClaims.TenantId(User) is not null;
    /// <summary>An accountant working on a client (roadmap #24) does not own it, even before it is handed over.</summary>
    public bool IsClient => UserClaims.IsClient(User);
    public bool OwnsBusiness => IsOwner && HasBusiness && !IsClient;
    public bool HasActiveSubscription { get; private set; }
    /// <summary>The plan includes the binder: offered for download before closing.</summary>
    public bool HasPaidFeatures { get; private set; }
    public bool BusinessRemindersOff { get; private set; }
    /// <summary>Newsletter status of the sign-in address in this province: null (never asked), "P", "C" or "U".</summary>
    public string? NewsletterStatus { get; private set; }
    public bool NewsletterReady => newsletterOptions.IsReady;
    public string? Message { get; private set; }
    public string? Error { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Message = TempData[MessageKey] as string;
        return await LoadAsync(cancellationToken) ? Page() : SignedOut();
    }

    public async Task<IActionResult> OnPostEmailAsync(CancellationToken cancellationToken)
    {
        if (!LoginCodes.TryNormalizeEmail(NewEmail, out var email))
        {
            ModelState.AddModelError(nameof(NewEmail), t["InvalidEmail"]);
            return await LoadAsync(cancellationToken) ? Page() : SignedOut();
        }

        var token = LoginCodes.GenerateLinkToken();
        var link = Url.Page("/Account/ChangeEmail", pageHandler: null, values: new { culture = Culture, token }, protocol: Request.Scheme)!;
        var message = AccountEmails.ConfirmChange(t, Culture, email, link, RequestJurisdiction.Get(HttpContext));
        var status = await account.RequestEmailChangeAsync(UserClaims.UserId(User), email, token, Culture, message, cancellationToken, RequestJurisdiction.Get(HttpContext));
        if (status == EmailChangeRequestStatus.Sent) outbox.Notify();
        TempData[MessageKey] = status switch
        {
            EmailChangeRequestStatus.Sent => t["AccountEmailSent", email, AccountData.EmailChangeValidMinutes].Value,
            EmailChangeRequestStatus.Same => t["AccountEmailSame"].Value,
            _ => t["AccountEmailLimited"].Value,
        };
        return RedirectToPage(new { culture = Culture });
    }

    /// <summary>The user's own weekly reminder; the owner's switch on the dashboard still stops it for everyone.</summary>
    public async Task<IActionResult> OnPostRemindersAsync(bool on, CancellationToken cancellationToken)
    {
        await account.SetWeeklyRemindersAsync(UserClaims.UserId(User), on, cancellationToken);
        TempData[MessageKey] = t[on ? "AccountRemindersOnSaved" : "AccountRemindersOffSaved"].Value;
        return RedirectToPage(null, null, new { culture = Culture }, "emails");
    }

    /// <summary>Newsletter for the sign-in address: subscribing goes through the usual email confirmation.</summary>
    public async Task<IActionResult> OnPostNewsletterAsync(bool subscribe, CancellationToken cancellationToken)
    {
        var email = User.FindFirstValue(ClaimTypes.Email);
        if (email is null) return SignedOut();
        var current = await newsletter.GetByEmailAsync(email, RequestJurisdiction.Get(HttpContext), cancellationToken);
        if (subscribe)
        {
            await newsletterSignup.RequestAsync(HttpContext, email, t["NlConsent"], cancellationToken);
            TempData[MessageKey] = t["AccountNewsletterSent", email].Value;
        }
        else if (current is { Status: "C", UnsubscribeToken: { } token })
        {
            await newsletter.UnsubscribeAsync(token, cancellationToken);
            TempData[MessageKey] = t["AccountNewsletterStopped"].Value;
        }
        return RedirectToPage(null, null, new { culture = Culture }, "emails");
    }

    /// <summary>
    /// Signs the user out on every other computer and phone (at their next recheck, within a minute); this browser
    /// stays signed in with the new session version.
    /// </summary>
    public async Task<IActionResult> OnPostSignOutEverywhereAsync(CancellationToken cancellationToken)
    {
        var userId = UserClaims.UserId(User);
        if (await auth.EndSessionsAsync(userId, cancellationToken) is null
            || await auth.GetUserAsync(userId, cancellationToken) is not { } user)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return SignedOut();
        }
        await UserClaims.SignInAsync(HttpContext, user);
        TempData[MessageKey] = t["AccountSessionsEnded"].Value;
        return RedirectToPage(new { culture = Culture });
    }

    /// <summary>The owner gets the whole business as a ZIP; anyone else gets what Complice keeps about them.</summary>
    public async Task<IActionResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        var today = OntarioClock.Today.ToString("yyyy-MM-dd");
        if (OwnsBusiness)
        {
            var zip = await export.BuildAsync(UserClaims.TenantId(User)!.Value, cancellationToken);
            return File(zip, "application/zip", $"complice-export-{today}.zip");
        }

        var me = await account.ExportUserAsync(UserClaims.UserId(User), cancellationToken);
        if (me is null) return SignedOut();
        var businessName = HasBusiness ? (await business.GetAsync(UserClaims.TenantId(User)!.Value, cancellationToken))?.LegalName : null;
        var json = JsonSerializer.SerializeToUtf8Bytes(new { account = me, business = businessName },
            new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        return File(json, "application/json", $"complice-my-data-{today}.json");
    }

    /// <summary>A manager, or an owner with no business, deletes their own account.</summary>
    public async Task<IActionResult> OnPostDeleteAsync(CancellationToken cancellationToken)
    {
        if (!ConfirmDelete)
        {
            Error = t["AccountDeleteConfirmMissing"].Value;
            return await LoadAsync(cancellationToken) ? Page() : SignedOut();
        }
        // An accountant (roadmap #24): clients first, then the practice's subscription stops before the account goes.
        if (await practices.GetAsync(UserClaims.UserId(User), cancellationToken) is { } practice)
        {
            if (practice.ClientCount > 0) return await CloseErrorAsync("AccountRemoveClientsFirst", cancellationToken);
            if (practice.StripeCustomerId is { } practiceCustomer && IsBilling(practice.Status))
            {
                if (!stripe.IsConfigured) return await CloseErrorAsync("AccountCloseBillingError", cancellationToken);
                try
                {
                    await stripe.CancelAllNowAsync(practiceCustomer, cancellationToken);
                }
                catch (Stripe.StripeException ex)
                {
                    logger.LogError(ex, "Could not cancel the subscription of practice {PracticeId} while deleting the account.", practice.PracticeId);
                    return await CloseErrorAsync("AccountCloseBillingError", cancellationToken);
                }
            }
        }

        var status = await account.DeleteUserAsync(UserClaims.UserId(User), cancellationToken);
        if (status is DeleteUserStatus.CloseBusinessFirst or DeleteUserStatus.RemoveClientsFirst)
        {
            Error = t[status == DeleteUserStatus.CloseBusinessFirst ? "AccountCloseFirst" : "AccountRemoveClientsFirst"].Value;
            return await LoadAsync(cancellationToken) ? Page() : SignedOut();
        }
        return await SignOutToAsync("account");
    }

    /// <summary>The owner closes the business: the subscription stops now, everyone loses access, the data goes in 30 days.</summary>
    public async Task<IActionResult> OnPostCloseAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId || !OwnsBusiness) return RedirectToPage(new { culture = Culture });
        // An owner who is also an accountant with clients cannot close: their account goes with the business.
        if (await practices.GetAsync(UserClaims.UserId(User), cancellationToken) is { ClientCount: > 0 })
            return await CloseErrorAsync("AccountRemoveClientsFirst", cancellationToken);
        // The name is checked first: a typo cancels no subscription and saves nothing.
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null || profile.LegalName.Trim() != (ConfirmName ?? "").Trim())
            return await CloseErrorAsync("AccountCloseNameMismatch", cancellationToken);

        var plan = await billing.GetPlanAsync(tenantId, cancellationToken);
        if (plan?.StripeCustomerId is { } customerId && IsBilling(plan.Status))
        {
            if (!stripe.IsConfigured) return await CloseErrorAsync("AccountCloseBillingError", cancellationToken);
            try
            {
                await stripe.CancelAllNowAsync(customerId, cancellationToken);
            }
            catch (Stripe.StripeException ex)
            {
                logger.LogError(ex, "Could not cancel the subscription of tenant {TenantId} while closing it.", tenantId);
                return await CloseErrorAsync("AccountCloseBillingError", cancellationToken);
            }
        }

        // Director decision 2026-12-14: a copy of the records is saved now, in the business's own folder (deleted with
        // it), and the closing email links to it until the deletion.
        var copyKey = AccountData.ClosingCopyKey(profile.PublicId);
        await using (var copy = new MemoryStream(await export.BuildAsync(tenantId, cancellationToken)))
            await files.SaveAsync(copyKey, copy, "application/zip", cancellationToken);
        var token = LoginCodes.GenerateLinkToken();
        // Built by hand like the signing links: the routing writes lowercase URLs, and the token is case-sensitive.
        var link = $"{Complice.Web.Signing.SiteLinks.Origin(HttpContext, profile.JurisdictionCode)}/{Culture}/closed-download/{token}";
        var message = AccountEmails.Closing(t, Culture, User.FindFirstValue(ClaimTypes.Email) ?? "", profile.LegalName,
            DateTime.UtcNow.AddDays(AccountData.ClosedKeepDays), AccountData.ClosedKeepDays, link, profile.JurisdictionCode);

        var status = await account.CloseBusinessAsync(tenantId, UserClaims.UserId(User), ConfirmName, cancellationToken,
            new ClosingNotice(LoginCodes.HashLinkToken(token), message));
        if (status == CloseBusinessStatus.Closed)
        {
            outbox.Notify();
            return await SignOutToAsync("business");
        }
        await files.DeleteAsync(copyKey, cancellationToken);   // not closed: no copy is kept
        return status switch
        {
            CloseBusinessStatus.NameMismatch => await CloseErrorAsync("AccountCloseNameMismatch", cancellationToken),
            CloseBusinessStatus.RemoveClientsFirst => await CloseErrorAsync("AccountRemoveClientsFirst", cancellationToken),
            _ => RedirectToPage(new { culture = Culture }),
        };
    }

    private static bool IsBilling(string? status) => status is "active" or "trialing" or "past_due" or "unpaid" or "incomplete";

    private async Task<IActionResult> CloseErrorAsync(string key, CancellationToken cancellationToken)
    {
        Error = t[key].Value;
        return await LoadAsync(cancellationToken) ? Page() : SignedOut();
    }

    private async Task<bool> LoadAsync(CancellationToken cancellationToken)
    {
        Me = await account.ExportUserAsync(UserClaims.UserId(User), cancellationToken);
        if (Me is null) return false;
        NewsletterStatus = (await newsletter.GetByEmailAsync(Me.Email, RequestJurisdiction.Get(HttpContext), cancellationToken))?.Status;
        if (UserClaims.TenantId(User) is { } tenantId)
        {
            var profile = await business.GetAsync(tenantId, cancellationToken);
            BusinessName = profile?.LegalName;
            BusinessRemindersOff = profile is { RemindersEnabled: false };
            if (IsOwner)
            {
                var plan = await billing.GetPlanAsync(tenantId, cancellationToken);
                HasActiveSubscription = IsBilling(plan?.Status);
                HasPaidFeatures = plan?.HasPaidFeatures == true;
            }
        }
        return true;
    }

    private IActionResult SignedOut() => RedirectToPage("/Account/SignIn", new { culture = Culture });

    private async Task<IActionResult> SignOutToAsync(string what)
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Account/Closed", new { culture = Culture, what });
    }
}
