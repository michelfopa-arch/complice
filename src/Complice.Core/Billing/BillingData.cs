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

    public static string LookupKey(string jurisdictionCode, string plan) => $"complice_{jurisdictionCode.ToLowerInvariant()}_{plan}_monthly";
}

/// <summary>A business's plan and subscription (billing.Plan_Get).</summary>
public sealed record PlanInfo
{
    public string Access { get; init; } = Billing.Access.Free;
    public DateTime TrialEndsUtc { get; init; }
    public string RecommendedPlan { get; init; } = Plans.Essentials;
    public string? PlanCode { get; init; }
    public string? Status { get; init; }
    public DateTime? CurrentPeriodEndUtc { get; init; }
    public bool CancelAtPeriodEnd { get; init; }
    public string? StripeCustomerId { get; init; }

    /// <summary>Paid features: unlimited policies, signatures, the binder, reminders.</summary>
    public bool HasPaidFeatures => Access != Billing.Access.Free;

    /// <summary>Length of the free trial, as billing.fn_Access counts it.</summary>
    public const int TrialDays = 14;

    /// <summary>
    /// Whole days left in the trial, counting today (0 when it has ended). Never more than 14: the database
    /// rounds CreatedUtc to the second, so right after sign-up it can be a fraction of a second in the future.
    /// </summary>
    public int TrialDaysLeft(DateTime nowUtc) => Math.Clamp((int)Math.Ceiling((TrialEndsUtc - nowUtc).TotalDays), 0, TrialDays);
}

/// <summary>A verified Stripe subscription event, reduced to what billing.Subscription mirrors.</summary>
public sealed record StripeSubscriptionEvent(
    string EventId, string EventType, DateTime CreatedUtc, int? TenantId,
    string? CustomerId, string? SubscriptionId, string? PlanCode, string? Status, DateTime? CurrentPeriodEndUtc, bool CancelAtPeriodEnd);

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
            e.CurrentPeriodEndUtc, e.CancelAtPeriodEnd,
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    internal static bool IsPlanRequired(SqlException ex) => ex.Number == PlanRequiredError;
}
