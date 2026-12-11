using System.Security.Claims;
using Complice.Core.Billing;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Billing;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>The business's plan: trial days left, the plan for its size through Stripe Checkout, and the Stripe portal once subscribed.</summary>
public class BillingModel(
    BusinessData business, BillingData billing, StripeBilling stripe, IStringLocalizer<SharedResource> t,
    ILogger<BillingModel> logger) : PageModel
{
    public const string MessageKey = "BillingMessage";

    public PlanInfo Plan { get; private set; } = new();
    public BusinessProfile? Business { get; private set; }
    public bool PaymentsReady => stripe.IsConfigured;
    public bool JustPaid { get; private set; }
    public string? Message { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    /// <summary>The plan for the business's size: Plus from 25 employees, else Essentials.</summary>
    public string PlanToOffer => Plan.RecommendedPlan;

    public async Task<IActionResult> OnGetAsync(bool done, CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;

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

    public async Task<IActionResult> OnPostCheckoutAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (!PaymentsReady) return RedirectToPage(new { culture = Culture });
        if (Plan.Access == Access.Paid && Plan.StripeCustomerId is not null) return await OnPostPortalAsync(cancellationToken);

        var url = await stripe.CheckoutUrlAsync(
            Business!.TenantId, Plan, Business.JurisdictionCode, PlanToOffer, Business.LegalName,
            User.FindFirstValue(ClaimTypes.Email) ?? "", Culture, ReturnUrl(), cancellationToken);
        return Redirect(url);
    }

    public async Task<IActionResult> OnPostPortalAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (!PaymentsReady || Plan.StripeCustomerId is not { } customerId) return RedirectToPage(new { culture = Culture });
        return Redirect(await stripe.PortalUrlAsync(customerId, ReturnUrl(), cancellationToken));
    }

    private string ReturnUrl() => $"{Request.Scheme}://{Request.Host}/{Culture}/app/billing";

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
        return Business is null ? NotFound() : null;
    }

    /// <summary>"$29/month" or "29 $/mois", from the plan code (prices are set in scripts/stripe-setup.ps1).</summary>
    public string Price(string plan) => t[plan == Plans.Plus ? "PricePlus" : "PriceEssentials"];
}
