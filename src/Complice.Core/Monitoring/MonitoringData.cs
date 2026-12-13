using System.Data;
using System.Text.Json;
using Complice.Core.Data;
using Complice.Core.Email;
using Dapper;

namespace Complice.Core.Monitoring;

public sealed record UsageRow(string EventCode, string Detail, int Today, int Last7, int Last30, int Total);

public sealed record AppErrorRow
{
    public int AppErrorId { get; init; }
    public string Source { get; init; } = "";
    public string? ExceptionType { get; init; }
    public string Message { get; init; } = "";
    public string? Detail { get; init; }
    public string? RequestPath { get; init; }
    public string? Reference { get; init; }
    public int Count { get; init; }
    public DateTime FirstSeenUtc { get; init; }
    public DateTime LastSeenUtc { get; init; }
    public DateTime? ResolvedUtc { get; init; }
    public bool IsOpen { get; init; }
    public bool IsNew { get; init; }
}

/// <summary>Usage counts and the error log (roadmap #19). Neither holds business data, so no tenant context is needed.</summary>
public sealed class MonitoringData(SqlConnectionFactory connections)
{
    /// <summary>At most one alert per kind of error in this many minutes.</summary>
    public const int AlertQuietMinutes = 60;

    public async Task AddUsageAsync(IReadOnlyCollection<UsageItem> items, CancellationToken cancellationToken = default)
    {
        if (items.Count == 0) return;
        var json = JsonSerializer.Serialize(items.Select(i => new
        {
            day = i.Day.ToString("yyyy-MM-dd"), j = i.JurisdictionCode, e = i.EventCode, d = i.Detail, n = i.Count,
        }));
        await using var connection = await connections.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(Proc("ops.Usage_AddBatch", new { ItemsJson = json }, cancellationToken));
    }

    public async Task RecordErrorsAsync(IReadOnlyCollection<ErrorEntry> entries, CancellationToken cancellationToken = default)
    {
        if (entries.Count == 0) return;
        var json = JsonSerializer.Serialize(entries.Select(e => new
        {
            f = e.Fingerprint, s = e.Source, x = e.ExceptionType, m = e.Message, d = e.Detail, p = e.RequestPath, r = e.Reference, n = 1,
            at = e.SeenUtc.ToString("yyyy-MM-ddTHH:mm:ss"),
        }));
        await using var connection = await connections.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(Proc("ops.AppError_Record", new { ItemsJson = json }, cancellationToken));
    }

    public async Task<IReadOnlyList<AppErrorRow>> ErrorsToAlertAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<AppErrorRow>(Proc("ops.AppError_ListToAlert", new { QuietMinutes = AlertQuietMinutes }, cancellationToken))).AsList();
    }

    /// <summary>Queues <paramref name="email"/> to each address and marks the errors alerted. Returns the emails queued.</summary>
    public async Task<int> QueueAlertAsync(IReadOnlyCollection<string> to, IEnumerable<int> errorIds, EmailMessage email, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<int>(Proc("ops.AppError_QueueAlert", new
        {
            ToJson = JsonSerializer.Serialize(to),
            IdsJson = JsonSerializer.Serialize(errorIds),
            email.Subject,
            email.TextBody,
            email.HtmlBody,
        }, cancellationToken));
    }

    public async Task<IReadOnlyList<UsageRow>> UsageAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<UsageRow>(Proc("ops.Admin_Usage", null, cancellationToken))).AsList();
    }

    /// <param name="reference">Only the errors with this reference code (roadmap #43).</param>
    public async Task<IReadOnlyList<AppErrorRow>> ErrorsAsync(int top = 50, CancellationToken cancellationToken = default, string? reference = null)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<AppErrorRow>(Proc("ops.Admin_Errors", new { Top = top, Reference = reference }, cancellationToken))).AsList();
    }

    public async Task<bool> ResolveErrorAsync(int appErrorId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<bool>(Proc("ops.Admin_ResolveError", new { AppErrorId = appErrorId }, cancellationToken));
    }

    private static CommandDefinition Proc(string name, object? parameters, CancellationToken cancellationToken) =>
        new(name, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken);
}
