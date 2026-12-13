using System.Data;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Auth;

/// <summary>
/// The accountant plan (roadmap #24, decided 2026-12-12): $149 a month covers up to 25 client businesses, which pay
/// nothing. A practice gets clients two ways: the accountant sets a business up (and can hand it to its owner by email),
/// or a business invites its accountant. The Stripe price carries the lookup key "complice_{jurisdiction}_accountant_monthly".
/// </summary>
public static class Practices
{
    /// <summary>Active clients a practice may have: a hard limit.</summary>
    public const int MaxClients = 25;

    /// <summary>The plan code in the Stripe lookup key (see Billing.Plans.LookupKey).</summary>
    public const string PlanCode = "accountant";
}

/// <summary>The kinds of invitation (auth.Invitation.Kind).</summary>
public static class InvitationKinds
{
    public const string Manager = "manager";
    public const string Owner = "owner";
    public const string Accountant = "accountant";

    public static bool IsKnown(string? kind) => kind is Manager or Owner or Accountant;
}

/// <summary>A user's accountant practice and its subscription (auth.Practice_Get).</summary>
public sealed record Practice
{
    public int PracticeId { get; init; }
    public string Name { get; init; } = "";
    public string? StripeCustomerId { get; init; }
    public string? Status { get; init; }
    public DateTime? CurrentPeriodEndUtc { get; init; }
    public bool CancelAtPeriodEnd { get; init; }
    /// <summary>"month" or "year" (roadmap #26).</summary>
    public string? BillingInterval { get; init; }
    public int ClientCount { get; init; }
    public bool HasOwnBusiness { get; init; }

    /// <summary>The subscription pays for the clients: active, trialing, or past due while Stripe retries the card.</summary>
    public bool IsSubscribed => Status is "active" or "trialing" or "past_due";

    public bool IsFull => ClientCount >= Practices.MaxClients;
}

/// <summary>A business a practice works on (auth.PracticeClient_List).</summary>
public sealed record PracticeClient
{
    public int TenantId { get; init; }
    public string ClientName { get; init; } = "";
    public string AddedHow { get; init; } = "created";
    public DateTime AddedUtc { get; init; }
    public string? OwnerEmail { get; init; }
    public string? InvitedOwnerEmail { get; init; }
    public bool IsOpen { get; init; }

    public bool HasOwner => OwnerEmail is not null;
}

public enum RemoveClientStatus { Removed, Closed, NotAClient, NameMismatch }

/// <summary>A verified Stripe subscription event for a practice.</summary>
public sealed record PracticeSubscriptionEvent(
    string EventId, string EventType, DateTime CreatedUtc, int PracticeId,
    string? CustomerId, string? SubscriptionId, string? Status, DateTime? CurrentPeriodEndUtc, bool CancelAtPeriodEnd,
    string? BillingInterval = null);

/// <summary>Calls the accountant practice procedures (roadmap #24).</summary>
public sealed class PracticeData(SqlConnectionFactory connections)
{
    private const int NameMismatchError = 50091;
    private const int PracticeRequiredError = 50096;

    public async Task<Practice?> GetAsync(int userId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<Practice>(new CommandDefinition(
            "auth.Practice_Get", new { UserId = userId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Starts the practice, or renames it. The name must not be blank.</summary>
    public async Task<int> SaveAsync(int userId, string name, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<int>(new CommandDefinition(
            "auth.Practice_Save", new { UserId = userId, Name = name }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<PracticeClient>> ListClientsAsync(int userId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<PracticeClient>(new CommandDefinition(
            "auth.PracticeClient_List", new { UserId = userId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>Opens a client (or the user's own business, <paramref name="tenantId"/> null). Null when it is not a client.</summary>
    public async Task<SignedInUser?> OpenAsync(int userId, int? tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        try
        {
            return await connection.QuerySingleOrDefaultAsync<SignedInUser>(new CommandDefinition(
                "auth.Practice_Open", new { UserId = userId, TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        }
        catch (SqlException ex) when (ex.Number == PracticeRequiredError)
        {
            return null;
        }
    }

    /// <summary>
    /// Stops working on a client. A client with no owner yet is closed instead, which <paramref name="confirmName"/>
    /// (its name, typed) confirms.
    /// </summary>
    public async Task<RemoveClientStatus> RemoveClientAsync(
        int userId, int tenantId, string? confirmName, int keepDays, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var closed = await connection.QuerySingleAsync<bool>(new CommandDefinition("auth.PracticeClient_Remove",
                new { UserId = userId, TenantId = tenantId, ConfirmName = confirmName, KeepDays = keepDays },
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return closed ? RemoveClientStatus.Closed : RemoveClientStatus.Removed;
        }
        catch (SqlException ex) when (ex.Number is PracticeRequiredError or NameMismatchError)
        {
            return ex.Number == PracticeRequiredError ? RemoveClientStatus.NotAClient : RemoveClientStatus.NameMismatch;
        }
    }

    public async Task SetCustomerAsync(int practiceId, string stripeCustomerId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition("billing.PracticeCustomer_Set",
            new { PracticeId = practiceId, StripeCustomerId = stripeCustomerId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Applies the event once. False when already processed, older than the stored state, or for another customer.</summary>
    public async Task<bool> ApplyEventAsync(PracticeSubscriptionEvent e, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<bool>(new CommandDefinition("billing.PracticeStripeEvent_Apply", new
        {
            e.EventId, e.EventType, EventCreatedUtc = e.CreatedUtc, e.PracticeId,
            StripeCustomerId = e.CustomerId, StripeSubscriptionId = e.SubscriptionId, e.Status, e.CurrentPeriodEndUtc, e.CancelAtPeriodEnd, e.BillingInterval,
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}
