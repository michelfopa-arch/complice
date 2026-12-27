using System.Data;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Privacy;

/// <summary>
/// Requests from people who want to see, copy or correct their personal information (roadmap #92, Québec only). The
/// Commission d'accès à l'information says a business answers within 30 days, and that no answer within that time counts
/// as a refusal. The list follows the dates; it does not judge an answer.
/// </summary>
public static class PrivacyRequests
{
    /// <summary>Days to answer, counted from the date received.</summary>
    public const int AnswerDays = 30;

    /// <summary>An open request is "due soon" this many days before its last day.</summary>
    public const int SoonDays = 7;

    public static readonly IReadOnlyList<string> RequesterKinds = ["staff", "former_staff", "applicant", "customer", "other"];
    public static readonly IReadOnlyList<string> RequestKinds = ["see", "copy", "correct"];
    public static readonly IReadOnlyList<string> Answers = ["granted", "partly", "refused"];
}

public enum PrivacyRequestStatus { Open, DueSoon, Late, Answered }

/// <summary>One request: a reference chosen by the owner, who asks, what for, and the answer once given.</summary>
public sealed record PrivacyRequest
{
    public int PrivacyRequestId { get; init; }
    public string Reference { get; init; } = "";
    public string RequesterKind { get; init; } = "";
    public string RequestKind { get; init; } = "";
    public DateTime ReceivedOn { get; init; }
    public DateTime? AnsweredOn { get; init; }
    public string? Answer { get; init; }
    public string? Notes { get; init; }

    public bool IsOpen => AnsweredOn is null;

    /// <summary>The 30th day after the date received, as a plain calendar date.</summary>
    public DateOnly DueOn => DateOnly.FromDateTime(ReceivedOn).AddDays(PrivacyRequests.AnswerDays);

    /// <summary>Late from the day after <see cref="DueOn"/>, never once answered.</summary>
    public PrivacyRequestStatus StatusOn(DateOnly today) =>
        !IsOpen ? PrivacyRequestStatus.Answered
        : today > DueOn ? PrivacyRequestStatus.Late
        : today >= DueOn.AddDays(-PrivacyRequests.SoonDays) ? PrivacyRequestStatus.DueSoon
        : PrivacyRequestStatus.Open;

    /// <summary>Answered, but after the 30th day.</summary>
    public bool AnsweredLate => AnsweredOn is { } answered && DateOnly.FromDateTime(answered) > DueOn;

    public bool IsLate(DateOnly today) => StatusOn(today) == PrivacyRequestStatus.Late;
}

public enum SavePrivacyRequestStatus { Saved, OwnerRequired, QuebecOnly, ReferenceRequired, KindRequired, DatesInvalid, AnswerIncomplete, NotFound }

public sealed record SavePrivacyRequestResult(SavePrivacyRequestStatus Status, int? PrivacyRequestId = null);

/// <summary>Calls the request procedures. Every call runs on the business's connection.</summary>
public sealed class PrivacyRequestData(SqlConnectionFactory connections)
{
    private const int OwnerRequiredError = 50080;

    private static readonly IReadOnlyDictionary<int, SavePrivacyRequestStatus> Errors = new Dictionary<int, SavePrivacyRequestStatus>
    {
        [OwnerRequiredError] = SavePrivacyRequestStatus.OwnerRequired,
        [50102] = SavePrivacyRequestStatus.ReferenceRequired,
        [50220] = SavePrivacyRequestStatus.DatesInvalid,
        [50221] = SavePrivacyRequestStatus.KindRequired,
        [50222] = SavePrivacyRequestStatus.AnswerIncomplete,
        [50223] = SavePrivacyRequestStatus.NotFound,
        [50224] = SavePrivacyRequestStatus.QuebecOnly,
    };

    /// <summary>Open requests first, the soonest to answer at the top. Empty for anyone but the owner.</summary>
    public async Task<IReadOnlyList<PrivacyRequest>> ListAsync(int tenantId, int actorUserId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<PrivacyRequest>(new CommandDefinition("tenant.PrivacyRequest_List",
            new { TenantId = tenantId, ActorUserId = actorUserId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>Open requests, for the owner's weekly reminder.</summary>
    public async Task<IReadOnlyList<PrivacyRequest>> ListOpenAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<PrivacyRequest>(new CommandDefinition("tenant.PrivacyRequest_ListOpen",
            new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>Records a request (<paramref name="privacyRequestId"/> null) or corrects it.</summary>
    public Task<SavePrivacyRequestResult> SaveAsync(int tenantId, int actorUserId, int? privacyRequestId,
        string? reference, string? requesterKind, string? requestKind, DateOnly? receivedOn, CancellationToken cancellationToken = default) =>
        RunAsync(tenantId, "tenant.PrivacyRequest_Save", new
        {
            TenantId = tenantId, ActorUserId = actorUserId, PrivacyRequestId = privacyRequestId,
            Reference = reference, RequesterKind = requesterKind, RequestKind = requestKind, ReceivedOn = Date(receivedOn),
        }, cancellationToken);

    /// <summary>Records the answer and the note; no date and no answer keeps the request open, or opens it again.</summary>
    public Task<SavePrivacyRequestResult> AnswerAsync(int tenantId, int actorUserId, int privacyRequestId,
        DateOnly? answeredOn, string? answer, string? notes, CancellationToken cancellationToken = default) =>
        RunAsync(tenantId, "tenant.PrivacyRequest_Answer", new
        {
            TenantId = tenantId, ActorUserId = actorUserId, PrivacyRequestId = privacyRequestId,
            AnsweredOn = Date(answeredOn), Answer = answer, Notes = notes,
        }, cancellationToken);

    /// <summary>False when there was no such request, or the actor is not the owner.</summary>
    public async Task<bool> DeleteAsync(int tenantId, int actorUserId, int privacyRequestId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            return await connection.QuerySingleAsync<bool>(new CommandDefinition("tenant.PrivacyRequest_Delete",
                new { TenantId = tenantId, ActorUserId = actorUserId, PrivacyRequestId = privacyRequestId },
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        }
        catch (SqlException ex) when (ex.Number == OwnerRequiredError)
        {
            return false;
        }
    }

    private async Task<SavePrivacyRequestResult> RunAsync(int tenantId, string procedure, object parameters, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var id = await connection.QuerySingleAsync<int>(new CommandDefinition(procedure, parameters,
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new SavePrivacyRequestResult(SavePrivacyRequestStatus.Saved, id);
        }
        catch (SqlException ex) when (Errors.ContainsKey(ex.Number))
        {
            return new SavePrivacyRequestResult(Errors[ex.Number]);
        }
    }

    private static DateTime? Date(DateOnly? date) => date?.ToDateTime(TimeOnly.MinValue);
}
