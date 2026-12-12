using System.Collections.Concurrent;
using Complice.Core.Billing;
using Stripe;
using Stripe.Checkout;

namespace Complice.Web.Billing;

/// <summary>Stripe settings. Secrets come from user secrets on a laptop and Key Vault on Azure, never from git.</summary>
public sealed class StripeOptions
{
    public const string SectionName = "Stripe";

    /// <summary>sk_test_... on laptops and until launch; sk_live_... in production after launch.</summary>
    public string? SecretKey { get; set; }

    /// <summary>whsec_...: from "stripe listen" on a laptop, from the webhook endpoint on Azure (scripts/stripe-setup.ps1).</summary>
    public string? WebhookSecret { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(SecretKey);
}

/// <summary>
/// Stripe Checkout for new subscriptions and the Customer Portal for everything after (AD-10).
/// Prices are found by lookup key (complice_on_essentials_monthly), created by scripts/stripe-setup.ps1.
/// </summary>
public sealed class StripeBilling(StripeOptions options, BillingData billing)
{
    private readonly ConcurrentDictionary<string, string> _priceIds = new();
    private string? _portalConfigurationId;
    private readonly StripeClient? _client = options.IsConfigured ? new StripeClient(options.SecretKey) : null;

    public bool IsConfigured => _client is not null;

    private StripeClient Client => _client ?? throw new InvalidOperationException(
        "Stripe:SecretKey is not set. Run scripts/stripe-setup.ps1 (laptop) or scripts/azure-provision.ps1 (Azure).");

    /// <summary>Starts a Stripe Checkout for the plan; returns the page to send the owner to.</summary>
    public async Task<string> CheckoutUrlAsync(
        int tenantId, PlanInfo plan, string jurisdictionCode, string planCode, string legalName, string email,
        string language, string returnUrl, CancellationToken cancellationToken)
    {
        var customerId = plan.StripeCustomerId ?? await CreateCustomerAsync(tenantId, legalName, email, language, cancellationToken);
        var session = await new SessionService(Client).CreateAsync(new SessionCreateOptions
        {
            Mode = "subscription",
            Customer = customerId,
            ClientReferenceId = tenantId.ToString(),
            LineItems = [new SessionLineItemOptions { Price = await PriceIdAsync(jurisdictionCode, planCode, cancellationToken), Quantity = 1 }],
            SubscriptionData = new SessionSubscriptionDataOptions
            {
                Metadata = new Dictionary<string, string> { ["tenant_id"] = tenantId.ToString(), ["plan"] = planCode },
            },
            AllowPromotionCodes = true,
            Locale = language == "fr" ? "fr-CA" : "en",
            SuccessUrl = returnUrl + "?done=1",
            CancelUrl = returnUrl,
        }, cancellationToken: cancellationToken);
        return session.Url;
    }

    /// <summary>The Stripe Customer Portal: change card, see invoices, cancel.</summary>
    public async Task<string> PortalUrlAsync(string customerId, string returnUrl, CancellationToken cancellationToken)
    {
        var session = await new Stripe.BillingPortal.SessionService(Client).CreateAsync(new Stripe.BillingPortal.SessionCreateOptions
        {
            Customer = customerId,
            ReturnUrl = returnUrl,
            Configuration = await PortalConfigurationIdAsync(cancellationToken),
        }, cancellationToken: cancellationToken);
        return session.Url;
    }

    /// <summary>The portal settings made by scripts/stripe-setup.ps1 (metadata app=complice), else Stripe's default.</summary>
    private async Task<string?> PortalConfigurationIdAsync(CancellationToken cancellationToken)
    {
        if (_portalConfigurationId is not null) return _portalConfigurationId;
        var list = await new Stripe.BillingPortal.ConfigurationService(Client).ListAsync(
            new Stripe.BillingPortal.ConfigurationListOptions { Active = true, Limit = 100 }, cancellationToken: cancellationToken);
        return _portalConfigurationId = list.Data.FirstOrDefault(c => c.Metadata.TryGetValue("app", out var app) && app == "complice")?.Id;
    }

    /// <summary>
    /// Reads the customer's subscriptions from Stripe and stores the latest, so the owner sees their plan as soon as
    /// they come back from Checkout instead of waiting for the webhook. The webhook then stays the normal path.
    /// </summary>
    public async Task SyncAsync(int tenantId, string customerId, CancellationToken cancellationToken)
    {
        var list = await new SubscriptionService(Client).ListAsync(
            new SubscriptionListOptions { Customer = customerId, Status = "all", Limit = 1 }, cancellationToken: cancellationToken);
        if (list.Data.FirstOrDefault() is not { } subscription) return;

        var now = DateTime.UtcNow;
        await billing.ApplyEventAsync(
            ToEvent($"sync_{subscription.Id}_{now.Ticks}", "sync", now, subscription, tenantId), cancellationToken);
    }

    /// <summary>
    /// Closing the business: cancels every subscription of the customer that still bills, at once and without a refund
    /// (terms §4). The customer stays in Stripe for the billing records tax law requires.
    /// </summary>
    public async Task CancelAllNowAsync(string customerId, CancellationToken cancellationToken)
    {
        var service = new SubscriptionService(Client);
        var list = await service.ListAsync(
            new SubscriptionListOptions { Customer = customerId, Status = "all", Limit = 20 }, cancellationToken: cancellationToken);
        foreach (var subscription in list.Data.Where(s => s.Status is not ("canceled" or "incomplete_expired")))
        {
            await service.CancelAsync(subscription.Id, new SubscriptionCancelOptions { Prorate = false, InvoiceNow = false }, cancellationToken: cancellationToken);
        }
    }

    /// <summary>Verifies the signature and applies a subscription event. Unknown event types are ignored.</summary>
    public async Task<bool> HandleWebhookAsync(string json, string signature, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.WebhookSecret))
        {
            throw new InvalidOperationException("Stripe:WebhookSecret is not set.");
        }

        // Throws StripeException when the signature is wrong or too old (replayed).
        var stripeEvent = EventUtility.ConstructEvent(json, signature, options.WebhookSecret, throwOnApiVersionMismatch: false);
        if (stripeEvent.Data.Object is not Subscription subscription || !stripeEvent.Type.StartsWith("customer.subscription.", StringComparison.Ordinal))
        {
            return false;
        }

        var tenantId = subscription.Metadata.TryGetValue("tenant_id", out var value) && int.TryParse(value, out var id) ? id : (int?)null;
        return await billing.ApplyEventAsync(ToEvent(stripeEvent.Id, stripeEvent.Type, stripeEvent.Created, subscription, tenantId), cancellationToken);
    }

    private static StripeSubscriptionEvent ToEvent(string id, string type, DateTime createdUtc, Subscription subscription, int? tenantId)
    {
        var item = subscription.Items?.Data.FirstOrDefault();
        return new StripeSubscriptionEvent(
            id, type, createdUtc, tenantId,
            subscription.CustomerId, subscription.Id,
            PlanFromLookupKey(item?.Price?.LookupKey) ?? (subscription.Metadata.TryGetValue("plan", out var plan) && Plans.IsKnown(plan) ? plan : null),
            type == "customer.subscription.deleted" ? "canceled" : subscription.Status,
            item?.CurrentPeriodEnd,
            subscription.CancelAtPeriodEnd);
    }

    /// <summary>"complice_on_plus_monthly" → "plus". Follows plan changes made in the portal.</summary>
    internal static string? PlanFromLookupKey(string? lookupKey) =>
        lookupKey?.Split('_') is [_, _, var plan, ..] && Plans.IsKnown(plan) ? plan : null;

    private async Task<string> CreateCustomerAsync(int tenantId, string legalName, string email, string language, CancellationToken cancellationToken)
    {
        var customer = await new CustomerService(Client).CreateAsync(new CustomerCreateOptions
        {
            Name = legalName,
            Email = email,
            PreferredLocales = [language == "fr" ? "fr-CA" : "en-CA"],
            Metadata = new Dictionary<string, string> { ["tenant_id"] = tenantId.ToString() },
        }, new RequestOptions { IdempotencyKey = $"customer-tenant-{tenantId}" }, cancellationToken);
        await billing.SetCustomerAsync(tenantId, customer.Id, cancellationToken);
        return customer.Id;
    }

    private async Task<string> PriceIdAsync(string jurisdictionCode, string planCode, CancellationToken cancellationToken)
    {
        var key = Plans.LookupKey(jurisdictionCode, planCode);
        if (_priceIds.TryGetValue(key, out var cached)) return cached;

        var prices = await new PriceService(Client).ListAsync(
            new PriceListOptions { LookupKeys = [key], Active = true, Limit = 1 }, cancellationToken: cancellationToken);
        var price = prices.Data.FirstOrDefault()
            ?? throw new InvalidOperationException($"No active Stripe price with lookup key '{key}'. Run scripts/stripe-setup.ps1.");
        return _priceIds[key] = price.Id;
    }
}
