using System.Collections.Concurrent;
using Complice.Core.Auth;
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

    /// <summary>
    /// Collect GST/HST with Stripe Tax (roadmap #26). Off until the operator registers for GST/HST (a small supplier
    /// does not collect it); then run scripts/stripe-setup.ps1 -GstHstNumber ... and set Stripe:CollectTax to true.
    /// Prices are tax-exclusive, so the amounts shown stay the same and the tax is added at checkout.
    /// </summary>
    public bool CollectTax { get; set; }

    /// <summary>
    /// Also ask for Stripe Checkout's own terms-of-service consent (consent_collection[terms_of_service]=required).
    /// Off by default: Stripe refuses it until the account has a terms of service URL (Dashboard, Settings, Public
    /// details). The app records its own acceptance before every Checkout either way (billing.PurchaseAcceptance).
    /// </summary>
    public bool RequireTermsConsent { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(SecretKey);
}

/// <summary>
/// Stripe Checkout for new subscriptions and the Customer Portal for everything after (AD-10).
/// Prices are found by lookup key (complice_on_essentials_monthly), created by scripts/stripe-setup.ps1.
/// </summary>
public sealed class StripeBilling(StripeOptions options, BillingData billing, PracticeData practices)
{
    private readonly ConcurrentDictionary<string, string> _priceIds = new();
    private readonly ConcurrentDictionary<string, string> _portalConfigurationIds = new();
    private readonly StripeClient? _client = options.IsConfigured ? new StripeClient(options.SecretKey) : null;

    public bool IsConfigured => _client is not null;

    private StripeClient Client => _client ?? throw new InvalidOperationException(
        "Stripe:SecretKey is not set. Run scripts/stripe-setup.ps1 (laptop) or scripts/azure-provision.ps1 (Azure).");

    /// <summary>Starts a Stripe Checkout for the plan, paid monthly or yearly; returns the page to send the owner to.</summary>
    public async Task<string> CheckoutUrlAsync(
        int tenantId, PlanInfo plan, string jurisdictionCode, string planCode, string interval, string legalName, string email,
        string language, string returnUrl, CancellationToken cancellationToken)
    {
        var customerId = await CustomerIdAsync(plan.StripeCustomerId, jurisdictionCode, language, () => CreateCustomerAsync(tenantId, legalName, email, jurisdictionCode, language, cancellationToken), cancellationToken);
        var session = await new SessionService(Client).CreateAsync(Prepared(new SessionCreateOptions
        {
            Mode = "subscription",
            Customer = customerId,
            ClientReferenceId = tenantId.ToString(),
            LineItems = [new SessionLineItemOptions { Price = await PriceIdByKeyAsync(Plans.LookupKey(jurisdictionCode, planCode, interval), cancellationToken), Quantity = 1 }],
            SubscriptionData = new SessionSubscriptionDataOptions
            {
                Metadata = new Dictionary<string, string> { ["tenant_id"] = tenantId.ToString(), ["plan"] = planCode },
            },
            AllowPromotionCodes = true,
            Locale = language == "fr" ? "fr-CA" : "en",
            SuccessUrl = returnUrl + "?done=true",   // "1" does not bind to a bool parameter
            CancelUrl = returnUrl,
        }), cancellationToken: cancellationToken);
        return session.Url;
    }

    /// <summary>Starts a Stripe Checkout for an accountant practice's plan (roadmap #24), monthly or yearly; returns the page to send them to.</summary>
    public async Task<string> PracticeCheckoutUrlAsync(
        Practice practice, string jurisdictionCode, string interval, string email, string language, string returnUrl, CancellationToken cancellationToken)
    {
        var customerId = await CustomerIdAsync(practice.StripeCustomerId, jurisdictionCode, language, () => CreatePracticeCustomerAsync(practice, email, jurisdictionCode, language, cancellationToken), cancellationToken);
        var session = await new SessionService(Client).CreateAsync(Prepared(new SessionCreateOptions
        {
            Mode = "subscription",
            Customer = customerId,
            ClientReferenceId = $"practice-{practice.PracticeId}",
            LineItems = [new SessionLineItemOptions { Price = await PriceIdByKeyAsync(Plans.LookupKey(jurisdictionCode, Practices.PlanCode, interval), cancellationToken), Quantity = 1 }],
            SubscriptionData = new SessionSubscriptionDataOptions
            {
                Metadata = new Dictionary<string, string> { ["practice_id"] = practice.PracticeId.ToString(), ["plan"] = Practices.PlanCode },
            },
            AllowPromotionCodes = true,
            Locale = language == "fr" ? "fr-CA" : "en",
            SuccessUrl = returnUrl + "?done=true",   // "1" does not bind to a bool parameter
            CancelUrl = returnUrl,
        }), cancellationToken: cancellationToken);
        return session.Url;
    }

    /// <summary>The settings every Checkout session shares: tax, and Stripe's own terms checkbox.</summary>
    private SessionCreateOptions Prepared(SessionCreateOptions session) => WithTermsConsent(WithTax(session));

    /// <summary>
    /// With <see cref="StripeOptions.RequireTermsConsent"/> on, Stripe Checkout also shows its own "I agree to the terms
    /// of service" checkbox (in addition to the one the app records before Checkout starts).
    /// </summary>
    private SessionCreateOptions WithTermsConsent(SessionCreateOptions session)
    {
        if (!options.RequireTermsConsent) return session;
        session.ConsentCollection = new SessionConsentCollectionOptions { TermsOfService = "required" };
        return session;
    }

    /// <summary>
    /// With <see cref="StripeOptions.CollectTax"/> on, Stripe Tax adds GST/HST from the customer's billing address,
    /// which Checkout then asks for and saves on the customer; a business may enter its own tax number.
    /// </summary>
    private SessionCreateOptions WithTax(SessionCreateOptions session)
    {
        if (!options.CollectTax) return session;
        session.AutomaticTax = new SessionAutomaticTaxOptions { Enabled = true };
        session.BillingAddressCollection = "required";
        session.CustomerUpdate = new SessionCustomerUpdateOptions { Address = "auto", Name = "auto" };
        session.TaxIdCollection = new SessionTaxIdCollectionOptions { Enabled = true };
        return session;
    }

    /// <summary>"month" or "year" from the subscription's price.</summary>
    internal static string? IntervalOf(Subscription subscription) =>
        subscription.Items?.Data.FirstOrDefault()?.Price?.Recurring?.Interval is { } interval && BillingIntervals.IsKnown(interval) ? interval : null;

    /// <summary>Like <see cref="SyncAsync"/>, for a practice coming back from Checkout.</summary>
    public async Task SyncPracticeAsync(int practiceId, string customerId, CancellationToken cancellationToken)
    {
        var list = await new SubscriptionService(Client).ListAsync(
            new SubscriptionListOptions { Customer = customerId, Status = "all", Limit = 1 }, cancellationToken: cancellationToken);
        if (list.Data.FirstOrDefault() is not { } subscription) return;
        var now = DateTime.UtcNow;
        await practices.ApplyEventAsync(ToPracticeEvent($"sync_{subscription.Id}_{now.Ticks}", "sync", now, subscription, practiceId), cancellationToken);
    }

    /// <summary>
    /// Starts a Stripe Checkout that pays once for one policy (<paramref name="templateCode"/>) or every policy (null),
    /// roadmap #23. Stripe makes an invoice for it, so the owner gets a receipt. Comes back with the session id.
    /// </summary>
    public async Task<string> PurchaseCheckoutUrlAsync(
        int tenantId, PlanInfo plan, string jurisdictionCode, string? templateCode, string legalName, string email,
        string language, string returnUrl, CancellationToken cancellationToken)
    {
        var customerId = await CustomerIdAsync(plan.StripeCustomerId, jurisdictionCode, language, () => CreateCustomerAsync(tenantId, legalName, email, jurisdictionCode, language, cancellationToken), cancellationToken);
        var metadata = new Dictionary<string, string>
        {
            ["tenant_id"] = tenantId.ToString(), ["purchase"] = templateCode ?? Purchases.AllPolicies,
        };
        var session = await new SessionService(Client).CreateAsync(Prepared(new SessionCreateOptions
        {
            Mode = "payment",
            Customer = customerId,
            ClientReferenceId = tenantId.ToString(),
            LineItems = [new SessionLineItemOptions { Price = await PriceIdByKeyAsync(Purchases.LookupKey(jurisdictionCode, templateCode), cancellationToken), Quantity = 1 }],
            Metadata = metadata,
            PaymentIntentData = new SessionPaymentIntentDataOptions { Metadata = metadata },
            InvoiceCreation = new SessionInvoiceCreationOptions { Enabled = true },
            AllowPromotionCodes = true,
            Locale = language == "fr" ? "fr-CA" : "en",
            SuccessUrl = returnUrl + "?purchase={CHECKOUT_SESSION_ID}",
            CancelUrl = returnUrl,
        }), cancellationToken: cancellationToken);
        return session.Url;
    }

    /// <summary>
    /// Reads a Checkout session back when the owner returns from paying, and records the purchase if it is paid and
    /// belongs to <paramref name="tenantId"/>, so the policy unlocks without waiting for the webhook.
    /// </summary>
    public async Task<bool> SyncPurchaseAsync(int tenantId, string sessionId, CancellationToken cancellationToken)
    {
        var session = await new SessionService(Client).GetAsync(sessionId, cancellationToken: cancellationToken);
        if (ToPurchase(session) is not { } purchase || purchase.TenantId != tenantId) return false;
        await billing.RecordPurchaseAsync(purchase, cancellationToken);
        return true;
    }

    /// <summary>A paid one-time Checkout session made by <see cref="PurchaseCheckoutUrlAsync"/>, else null.</summary>
    internal static PaidPurchase? ToPurchase(Session session)
    {
        if (session.Mode != "payment" || session.PaymentStatus != "paid") return null;
        if (!session.Metadata.TryGetValue("tenant_id", out var value) || !int.TryParse(value, out var tenantId)) return null;
        if (!session.Metadata.TryGetValue("purchase", out var what) || string.IsNullOrWhiteSpace(what)) return null;
        return new PaidPurchase(
            tenantId, what == Purchases.AllPolicies ? null : what, (int)(session.AmountTotal ?? 0), session.Currency ?? "cad",
            session.Id, session.PaymentIntentId, session.Created);
    }

    /// <summary>
    /// The Stripe Customer Portal: change card, see invoices, switch between monthly and yearly, cancel. A practice
    /// (<paramref name="practice"/>) gets its own settings, so it can only switch between the accountant prices.
    /// </summary>
    public async Task<string> PortalUrlAsync(string customerId, string returnUrl, CancellationToken cancellationToken, bool practice = false, string jurisdictionCode = "ON")
    {
        var session = await new Stripe.BillingPortal.SessionService(Client).CreateAsync(new Stripe.BillingPortal.SessionCreateOptions
        {
            Customer = customerId,
            ReturnUrl = returnUrl,
            Configuration = await PortalConfigurationIdAsync(practice ? "practice" : jurisdictionCode == "ON" ? "business" : $"business-{jurisdictionCode.ToLowerInvariant()}", cancellationToken),
        }, cancellationToken: cancellationToken);
        return session.Url;
    }

    /// <summary>
    /// The portal settings made by scripts/stripe-setup.ps1 (metadata app=complice, audience=business or practice).
    /// Audiences: business (Ontario), business-qc (Québec, roadmap #28), practice. The Ontario business setting falls
    /// back to the one with no audience (made before roadmap #26); otherwise Stripe's default.
    /// </summary>
    private async Task<string?> PortalConfigurationIdAsync(string audience, CancellationToken cancellationToken)
    {
        if (_portalConfigurationIds.TryGetValue(audience, out var cached)) return cached;
        var list = await new Stripe.BillingPortal.ConfigurationService(Client).ListAsync(
            new Stripe.BillingPortal.ConfigurationListOptions { Active = true, Limit = 100 }, cancellationToken: cancellationToken);
        var ours = list.Data.Where(c => c.Metadata.TryGetValue("app", out var app) && app == "complice").ToList();
        var id = ours.FirstOrDefault(c => c.Metadata.TryGetValue("audience", out var a) && a == audience)?.Id
            ?? (audience == "business" ? ours.FirstOrDefault(c => !c.Metadata.ContainsKey("audience"))?.Id : null);
        if (id is not null) _portalConfigurationIds[audience] = id;
        return id;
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

        // One-time purchases (roadmap #23): recorded once per session, stopped when fully refunded.
        if (stripeEvent.Type is "checkout.session.completed" or "checkout.session.async_payment_succeeded" && stripeEvent.Data.Object is Session session)
        {
            return ToPurchase(session) is { } purchase && await billing.RecordPurchaseAsync(purchase, cancellationToken);
        }
        if (stripeEvent.Type == "charge.refunded" && stripeEvent.Data.Object is Charge charge)
        {
            return await RefundAsync(charge, cancellationToken);
        }

        if (stripeEvent.Data.Object is not Subscription subscription || !stripeEvent.Type.StartsWith("customer.subscription.", StringComparison.Ordinal))
        {
            return false;
        }

        // An accountant practice's plan (roadmap #24).
        if (subscription.Metadata.TryGetValue("practice_id", out var practiceValue) && int.TryParse(practiceValue, out var practiceId))
        {
            return await practices.ApplyEventAsync(ToPracticeEvent(stripeEvent.Id, stripeEvent.Type, stripeEvent.Created, subscription, practiceId), cancellationToken);
        }

        var tenantId = subscription.Metadata.TryGetValue("tenant_id", out var value) && int.TryParse(value, out var id) ? id : (int?)null;
        return await billing.ApplyEventAsync(ToEvent(stripeEvent.Id, stripeEvent.Type, stripeEvent.Created, subscription, tenantId), cancellationToken);
    }

    /// <summary>
    /// A charge refunded in full: the purchase it paid stops counting. The business is read from the payment's
    /// metadata, since a connection without a business sees no purchases (Row-Level Security). Partial refunds keep it.
    /// </summary>
    private async Task<bool> RefundAsync(Charge charge, CancellationToken cancellationToken)
    {
        if (!charge.Refunded || charge.PaymentIntentId is not { } paymentIntentId) return false;
        var intent = await new PaymentIntentService(Client).GetAsync(paymentIntentId, cancellationToken: cancellationToken);
        if (!intent.Metadata.ContainsKey("purchase")
            || !intent.Metadata.TryGetValue("tenant_id", out var value) || !int.TryParse(value, out var tenantId)) return false;
        return await billing.RefundPurchaseAsync(tenantId, paymentIntentId, cancellationToken);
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
            subscription.CancelAtPeriodEnd,
            IntervalOf(subscription));
    }

    private static PracticeSubscriptionEvent ToPracticeEvent(string id, string type, DateTime createdUtc, Subscription subscription, int practiceId) =>
        new(id, type, createdUtc, practiceId, subscription.CustomerId, subscription.Id,
            type == "customer.subscription.deleted" ? "canceled" : subscription.Status,
            subscription.Items?.Data.FirstOrDefault()?.CurrentPeriodEnd, subscription.CancelAtPeriodEnd, IntervalOf(subscription));

    /// <summary>"complice_on_plus_monthly" → "plus". Follows plan changes made in the portal.</summary>
    internal static string? PlanFromLookupKey(string? lookupKey) =>
        lookupKey?.Split('_') is [_, _, var plan, ..] && Plans.IsKnown(plan) ? plan : null;

    /// <summary>The Stripe customer to bill, created when there is none. A Québec customer created earlier with English
    /// invoices is switched to French before it pays again (<see cref="InvoiceLanguage"/>).</summary>
    private async Task<string> CustomerIdAsync(string? existing, string jurisdictionCode, string language, Func<Task<string>> create, CancellationToken cancellationToken)
    {
        if (existing is null) return await create();
        if (jurisdictionCode == "QC")
            await new CustomerService(Client).UpdateAsync(existing, new CustomerUpdateOptions { PreferredLocales = [InvoiceLanguage.Locale(jurisdictionCode, language)] }, cancellationToken: cancellationToken);
        return existing;
    }

    private async Task<string> CreateCustomerAsync(int tenantId, string legalName, string email, string jurisdictionCode, string language, CancellationToken cancellationToken)
    {
        var customer = await new CustomerService(Client).CreateAsync(new CustomerCreateOptions
        {
            Name = legalName,
            Email = email,
            PreferredLocales = [InvoiceLanguage.Locale(jurisdictionCode, language)],
            Metadata = new Dictionary<string, string> { ["tenant_id"] = tenantId.ToString() },
        }, new RequestOptions { IdempotencyKey = $"customer-tenant-{tenantId}" }, cancellationToken);
        await billing.SetCustomerAsync(tenantId, customer.Id, cancellationToken);
        return customer.Id;
    }

    private async Task<string> CreatePracticeCustomerAsync(Practice practice, string email, string jurisdictionCode, string language, CancellationToken cancellationToken)
    {
        var customer = await new CustomerService(Client).CreateAsync(new CustomerCreateOptions
        {
            Name = practice.Name,
            Email = email,
            PreferredLocales = [InvoiceLanguage.Locale(jurisdictionCode, language)],
            Metadata = new Dictionary<string, string> { ["practice_id"] = practice.PracticeId.ToString() },
        }, new RequestOptions { IdempotencyKey = $"customer-practice-{practice.PracticeId}" }, cancellationToken);
        await practices.SetCustomerAsync(practice.PracticeId, customer.Id, cancellationToken);
        return customer.Id;
    }

    private async Task<string> PriceIdByKeyAsync(string key, CancellationToken cancellationToken)
    {
        if (_priceIds.TryGetValue(key, out var cached)) return cached;

        var prices = await new PriceService(Client).ListAsync(
            new PriceListOptions { LookupKeys = [key], Active = true, Limit = 1 }, cancellationToken: cancellationToken);
        var price = prices.Data.FirstOrDefault()
            ?? throw new InvalidOperationException($"No active Stripe price with lookup key '{key}'. Run scripts/stripe-setup.ps1.");
        return _priceIds[key] = price.Id;
    }
}
