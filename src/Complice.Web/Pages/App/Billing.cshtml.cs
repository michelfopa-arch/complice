using System.Security.Claims;
using Complice.Core.Billing;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Billing;
using Complice.Web.Legal;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// The business's plan: trial days left, the plan for its size through Stripe Checkout, and the Stripe portal once
/// subscribed. Without a subscription, policies can also be bought once (roadmap #23).
/// </summary>
public class BillingModel(
    BusinessData business, BillingData billing, PolicyData policies, StripeBilling stripe, IStringLocalizer<SharedResource> t,
    ILogger<BillingModel> logger) : PageModel
{
    public const string MessageKey = "BillingMessage";

    public PlanInfo Plan { get; private set; } = new();
    public BusinessProfile? Business { get; private set; }
    /// <summary>Never for the operator's test businesses (roadmap item 116): no checkout, no portal.</summary>
    public bool PaymentsReady => stripe.IsConfigured && !Plan.IsTest;
    public bool JustPaid { get; private set; }
    public string? Message { get; private set; }
    public bool JustBought { get; private set; }
    public IReadOnlyList<PolicySummary> Policies { get; private set; } = [];
    public IReadOnlyList<PolicyPurchase> Purchases { get; private set; } = [];
    public string Culture => Cultures.Current(HttpContext);

    /// <summary>The plan for the business's size: Plus from 25 employees, else Essentials.</summary>
    public string PlanToOffer => Plan.RecommendedPlan;

    /// <summary>Policies that can be bought once now: not bought, or bought with the 12 months of updates over.</summary>
    public IEnumerable<PolicySummary> ToBuy => Policies.Where(p => p.BoughtUpdatesUntil is not { } until || until < DateTime.UtcNow);

    /// <summary>"Every policy" is offered unless an active purchase of it is still within its updates.</summary>
    public bool OfferAll => !Purchases.Any(p => p.IsAllPolicies && p.RefundedUtc is null && p.UpdatesUntilUtc > DateTime.UtcNow);

    public async Task<IActionResult> OnGetAsync(bool done, string? purchase, CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;

        if (!string.IsNullOrEmpty(purchase) && PaymentsReady)
        {
            try
            {
                if (await stripe.SyncPurchaseAsync(Business!.TenantId, purchase, cancellationToken)) await LoadAsync(cancellationToken);
            }
            catch (Stripe.StripeException ex)
            {
                logger.LogWarning(ex, "Could not read the purchase back from Stripe; the webhook will bring it.");
            }
            JustBought = true;
        }

        if (done && PaymentsReady && Plan.StripeCustomerId is { } customerId)
        {
            try
            {
                await stripe.SyncAsync(Business!.TenantId, customerId, cancellationToken);
                await LoadAsync(cancellationToken);
            }
            catch (Stripe.StripeException ex)
            {
                logger.LogWarning(ex, "Could not read the subscription back from Stripe; the webhook will bring it.");
            }
            JustPaid = true;
        }
        Message = TempData[MessageKey] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostCheckoutAsync(string? interval, bool acceptTerms, CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (!PaymentsReady) return RedirectToPage(new { culture = Culture });
        if (Plan.Access == Access.Paid && Plan.StripeCustomerId is not null) return await OnPostPortalAsync(cancellationToken);

        interval = BillingIntervals.IsKnown(interval) ? interval! : BillingIntervals.Month;
        if (!await billing.AcceptPurchaseTermsAsync(
            Business!.TenantId, UserClaims.UserId(User), acceptTerms, PurchaseKinds.Subscription, $"{PlanToOffer}_{interval}", LegalInfo.TermsVersion, Culture, cancellationToken))
        {
            return TermsMissing(Subscribe);
        }

        var url = await stripe.CheckoutUrlAsync(
            Business.TenantId, Plan, Business.JurisdictionCode, PlanToOffer, interval, Business.LegalName,
            User.FindFirstValue(ClaimTypes.Email) ?? "", Culture, ReturnUrl(), cancellationToken);
        return Redirect(url);
    }

    /// <summary>Pays once for one policy (<paramref name="code"/>) or, without a code, for every policy.</summary>
    public async Task<IActionResult> OnPostBuyAsync(string? code, bool acceptTerms, CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (!PaymentsReady || Plan.Access == Access.Paid) return RedirectToPage(new { culture = Culture });
        if (code is not null && !ToBuy.Any(p => p.TemplateCode == code)) return NotFound();
        if (code is null && !OfferAll) return RedirectToPage(new { culture = Culture });
        if (!await billing.AcceptPurchaseTermsAsync(
            Business!.TenantId, UserClaims.UserId(User), acceptTerms, code is null ? PurchaseKinds.AllPoliciesOnce : PurchaseKinds.PolicyOnce, code,
            LegalInfo.TermsVersion, Culture, cancellationToken))
        {
            return TermsMissing(Once);
        }

        var url = await stripe.PurchaseCheckoutUrlAsync(
            Business.TenantId, Plan, Business.JurisdictionCode, code, Business.LegalName,
            User.FindFirstValue(ClaimTypes.Email) ?? "", Culture, ReturnUrl(), cancellationToken);
        return Redirect(url);
    }

    public async Task<IActionResult> OnPostPortalAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (!PaymentsReady || Plan.StripeCustomerId is not { } customerId) return RedirectToPage(new { culture = Culture });
        return Redirect(await stripe.PortalUrlAsync(customerId, ReturnUrl(), cancellationToken, jurisdictionCode: Business!.JurisdictionCode));
    }

    private string ReturnUrl() => $"{Request.Scheme}://{Request.Host}/{Culture}/app/billing";

    /// <summary>Which form's terms box was left empty: <see cref="Subscribe"/> or <see cref="Once"/>.</summary>
    public string? TermsMissingFor { get; private set; }
    public const string Subscribe = "subscribe";
    public const string Once = "once";

    /// <summary>The terms checkbox shown in the form <paramref name="form"/>. One box is on the page at a time (the
    /// subscribe form's box covers the policies bought once too), so it shows the error whichever button was used.</summary>
    public PurchaseTermsBox TermsBox(string form) => new($"terms-{form}", TermsMissingFor is not null);

    /// <summary>The box was not ticked: no Checkout, the page again with the error (works without JavaScript).</summary>
    private PageResult TermsMissing(string form)
    {
        TermsMissingFor = form;
        Message = t["PurchaseTermsRequired"].Value;
        return Page();
    }

    private async Task<IActionResult?> LoadAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!UserClaims.IsOwner(User))
        {
            // Plan messages from other pages are kept: the manager then knows to ask the owner.
            var planMessage = TempData[MessageKey] as string;
            TempData[TeamModel.MessageKey] = (planMessage is null ? "" : planMessage + " ") + t["OwnerOnlyBilling"].Value;
            return RedirectToPage("/App/Team", new { culture = Culture });
        }
        Business = await business.GetAsync(tenantId, cancellationToken);
        Plan = await billing.GetPlanAsync(tenantId, cancellationToken) ?? new();
        Policies = await policies.ListAsync(tenantId, cancellationToken);
        Purchases = await billing.ListPurchasesAsync(tenantId, cancellationToken);
        return Business is null ? NotFound() : null;
    }

    /// <summary>"$29/month" or "29 $/mois", from the plan code (prices are set in scripts/stripe-setup.ps1).</summary>
    /// <summary>"$29/month", or with <paramref name="interval"/> "year" "$290/year".</summary>
    public string Price(string plan, string? interval = null) =>
        t[(plan == Plans.Plus ? "PricePlus" : "PriceEssentials") + (interval == BillingIntervals.Year ? "Yearly" : "")];
}
