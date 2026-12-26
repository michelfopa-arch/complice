using System.Data;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Billing;

/// <summary>What a business may use (billing.fn_Access).</summary>
public static class Access
{
    public const string Paid = "paid";
    public const string Trial = "trial";
    public const string Free = "free";
}

/// <summary>The plans sold. Stripe prices carry the lookup key "complice_{jurisdiction}_{plan}_monthly".</summary>
public static class Plans
{
    public const string Essentials = "essentials";
    public const string Plus = "plus";

    public static bool IsKnown(string? plan) => plan is Essentials or Plus;

    /// <summary>"complice_on_plus_monthly" or, paid by the year (roadmap #26), "complice_on_plus_yearly".</summary>
    public static string LookupKey(string jurisdictionCode, string plan, string interval = BillingIntervals.Month) =>
        $"complice_{jurisdictionCode.ToLowerInvariant()}_{plan}_{(interval == BillingIntervals.Year ? "yearly" : "monthly")}";
}

/// <summary>
/// How often a plan is paid (roadmap #26, decided 2026-12-12): every plan monthly or yearly, a year costing ten months.
/// </summary>
public static class BillingIntervals
{
    public const string Month = "month";
    public const string Year = "year";

    /// <summary>A year costs this many months.</summary>
    public const int MonthsPaidPerYear = 10;

    public static bool IsKnown(string? interval) => interval is Month or Year;

    /// <summary>The yearly price of a monthly amount.</summary>
    public static int YearlyCents(int monthlyCents) => monthlyCents * MonthsPaidPerYear;
}

/// <summary>
/// The language of a customer's invoices and receipts (Stripe's preferred_locales). Québec: always French, whatever the
/// page language, because the Charter of the French language (C-11, s. 57) says invoices and receipts are written in
/// French (legal review 2026-12-22, part 2). Elsewhere, the language of the page.
/// </summary>
public static class InvoiceLanguage
{
    public static string Locale(string jurisdictionCode, string language) =>
        jurisdictionCode == "QC" || language == "fr" ? "fr-CA" : "en-CA";
}

/// <summary>
/// Policies bought once, without a subscription (roadmap #23, decided 2026-12-12): one policy or every policy, with new
/// versions included for 12 months. Stripe prices carry the lookup keys below, created by scripts/stripe-setup.ps1.
/// </summary>
public static class Purchases
{
    /// <summary>Months of new versions included after buying.</summary>
    public const int UpdateMonths = 12;

    /// <summary>The Checkout metadata value for "every policy".</summary>
    public const string AllPolicies = "all";

    public static string LookupKey(string jurisdictionCode, string? templateCode) =>
        $"complice_{jurisdictionCode.ToLowerInvariant()}_{(templateCode is null ? "policies_all" : "policy")}_once";
}

/// <summary>What was bought when the purchase terms were accepted (billing.PurchaseAcceptance.Kind).</summary>
public static class PurchaseKinds
{
    public const string Subscription = "subscription";
    public const string PolicyOnce = "policy_once";
    public const string AllPoliciesOnce = "all_policies_once";
    public const string AccountantPlan = "accountant_plan";

    public static bool IsKnown(string? kind) => kind is Subscription or PolicyOnce or AllPoliciesOnce or AccountantPlan;
}

/// <summary>The purchase terms accepted before a Stripe Checkout (billing.PurchaseAcceptance_List).</summary>
public sealed record PurchaseAcceptance
{
    public int PurchaseAcceptanceId { get; init; }
    public int UserId { get; init; }
    public string Email { get; init; } = "";
    public string Kind { get; init; } = "";
    public string? Item { get; init; }
    public string TermsVersion { get; init; } = "";
    public string Culture { get; init; } = "en";
    public DateTime AcceptedUtc { get; init; }
}

/// <summary>A one-time purchase (billing.PolicyPurchase_List). TemplateCode NULL: every policy.</summary>
public sealed record PolicyPurchase
{
    public int PolicyPurchaseId { get; init; }
    public string? TemplateCode { get; init; }
    public string? TitleEn { get; init; }
    public string? TitleFr { get; init; }
    public int AmountCents { get; init; }
    public string Currency { get; init; } = "CAD";
    public DateTime PurchasedUtc { get; init; }
    public DateTime UpdatesUntilUtc { get; init; }
    public DateTime? RefundedUtc { get; init; }

    public bool IsAllPolicies => TemplateCode is null;
    public string? Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
}

/// <summary>A paid Stripe Checkout session for a one-time purchase, reduced to what billing.PolicyPurchase keeps.</summary>
public sealed record PaidPurchase(
    int TenantId, string? TemplateCode, int AmountCents, string Currency, string CheckoutSessionId, string? PaymentIntentId, DateTime PurchasedUtc);

/// <summary>A business's plan and subscription (billing.Plan_Get).</summary>
public sealed record PlanInfo
{
    /// <summary>The accountant practice whose $149 plan pays for this business (roadmap #24), else null.</summary>
    public string? CoveredBy { get; init; }
    public string Access { get; init; } = Billing.Access.Free;
    public DateTime TrialEndsUtc { get; init; }
    public string RecommendedPlan { get; init; } = Plans.Essentials;
    public string? PlanCode { get; init; }
    public string? Status { get; init; }
    public DateTime? CurrentPeriodEndUtc { get; init; }
    public bool CancelAtPeriodEnd { get; init; }
    public string? StripeCustomerId { get; init; }
    /// <summary>"month" or "year" (roadmap #26); null before Stripe has said.</summary>
    public string? BillingInterval { get; init; }
    /// <summary>The operator's test business (roadmap #116): always in its trial, never billed.</summary>
    public bool IsTest { get; init; }

    /// <summary>Paid features: unlimited policies, signatures, the binder, reminders.</summary>
    public bool HasPaidFeatures => Access != Billing.Access.Free;

    /// <summary>Length of the free trial, as billing.fn_Access counts it.</summary>
    public const int TrialDays = 14;

    /// <summary>
    /// Whole days left in the trial, counting today (0 when it has ended): 14 right after sign-up, more when the
    /// operator extended the trial (roadmap #56). The database rounds CreatedUtc to the second, so right after sign-up
    /// the end can be a fraction of a second more than 14 days away: a second of slack keeps that at 14.
    /// </summary>
    public int TrialDaysLeft(DateTime nowUtc) => Math.Max(0, (int)Math.Ceiling((TrialEndsUtc - nowUtc).TotalSeconds / 86400 - 1.0 / 86400));
}

/// <summary>A verified Stripe subscription event, reduced to what billing.Subscription mirrors.</summary>
public sealed record StripeSubscriptionEvent(
    string EventId, string EventType, DateTime CreatedUtc, int? TenantId,
    string? CustomerId, string? SubscriptionId, string? PlanCode, string? Status, DateTime? CurrentPeriodEndUtc, bool CancelAtPeriodEnd,
    string? BillingInterval = null);

/// <summary>Thrown when a free-plan business tries a paid feature (THROW 50060 PLAN_REQUIRED).</summary>
public sealed class PlanRequiredException() : Exception("This feature needs a paid plan or the trial.");

/// <summary>Calls the billing procedures (AD-10).</summary>
public sealed class BillingData(SqlConnectionFactory connections)
{
    public const int PlanRequiredError = 50060;

    public async Task<PlanInfo?> GetPlanAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<PlanInfo>(new CommandDefinition(
            "billing.Plan_Get", new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    public async Task SetCustomerAsync(int tenantId, string stripeCustomerId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            "billing.Customer_Set", new { TenantId = tenantId, StripeCustomerId = stripeCustomerId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Applies the event once. False when already processed, older than the stored state, or for another customer.</summary>
    public async Task<bool> ApplyEventAsync(StripeSubscriptionEvent e, CancellationToken cancellationToken = default)
    {
        // The business named in the subscription's metadata; events without one are only recorded.
        await using var connection = e.TenantId is { } tenantId
            ? await connections.OpenForTenantAsync(tenantId, cancellationToken)
            : await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<bool>(new CommandDefinition("billing.StripeEvent_Apply", new
        {
            e.EventId, e.EventType, EventCreatedUtc = e.CreatedUtc, e.TenantId,
            StripeCustomerId = e.CustomerId, StripeSubscriptionId = e.SubscriptionId, e.PlanCode, e.Status,
            e.CurrentPeriodEndUtc, e.CancelAtPeriodEnd, e.BillingInterval,
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Records a paid purchase once per Checkout session. True when recorded now, false when it already was.</summary>
    public async Task<bool> RecordPurchaseAsync(PaidPurchase purchase, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(purchase.TenantId, cancellationToken);
        return await connection.QuerySingleAsync<bool>(new CommandDefinition("billing.PolicyPurchase_Record", new
        {
            purchase.TenantId, purchase.TemplateCode, purchase.AmountCents, purchase.Currency,
            StripeCheckoutSessionId = purchase.CheckoutSessionId, StripePaymentIntentId = purchase.PaymentIntentId, purchase.PurchasedUtc,
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>A purchase fully refunded in Stripe stops counting. True when one was found.</summary>
    public async Task<bool> RefundPurchaseAsync(int tenantId, string paymentIntentId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(new CommandDefinition("billing.PolicyPurchase_Refund",
            new { TenantId = tenantId, StripePaymentIntentId = paymentIntentId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken)) > 0;
    }

    public async Task<IReadOnlyList<PolicyPurchase>> ListPurchasesAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<PolicyPurchase>(new CommandDefinition("billing.PolicyPurchase_List",
            new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>
    /// Records that the person accepted the purchase terms before a business's Stripe Checkout starts (director decision
    /// 2026-12-13). False, and nothing recorded, when the box was not ticked: no Checkout may start then.
    /// </summary>
    public async Task<bool> AcceptPurchaseTermsAsync(
        int tenantId, int userId, bool accepted, string kind, string? item, string termsVersion, string culture, CancellationToken cancellationToken = default)
    {
        if (!accepted) return false;
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        await RecordAcceptanceAsync(connection, tenantId, null, userId, kind, item, termsVersion, culture, cancellationToken);
        return true;
    }

    /// <summary>Like <see cref="AcceptPurchaseTermsAsync"/>, for the accountant plan of a practice (not a business).</summary>
    public async Task<bool> AcceptPracticeTermsAsync(
        int practiceId, int userId, bool accepted, string? item, string termsVersion, string culture, CancellationToken cancellationToken = default)
    {
        if (!accepted) return false;
        await using var connection = await connections.OpenAsync(cancellationToken);
        await RecordAcceptanceAsync(connection, null, practiceId, userId, PurchaseKinds.AccountantPlan, item, termsVersion, culture, cancellationToken);
        return true;
    }

    private static Task RecordAcceptanceAsync(
        SqlConnection connection, int? tenantId, int? practiceId, int userId, string kind, string? item, string termsVersion, string culture,
        CancellationToken cancellationToken)
    {
        if (!PurchaseKinds.IsKnown(kind)) throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown purchase kind.");
        return connection.ExecuteAsync(new CommandDefinition("billing.PurchaseAcceptance_Record", new
        {
            TenantId = tenantId, PracticeId = practiceId, UserId = userId, Kind = kind, Item = item,
            TermsVersion = termsVersion, Culture = culture == "fr" ? "fr" : "en",
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<PurchaseAcceptance>> ListAcceptancesAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<PurchaseAcceptance>(new CommandDefinition("billing.PurchaseAcceptance_List",
            new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    internal static bool IsPlanRequired(SqlException ex) => ex.Number == PlanRequiredError;
}
