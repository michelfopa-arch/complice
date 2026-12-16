using System.Data;
using Complice.Core.Data;
using Dapper;

namespace Complice.Core.Email;

/// <param name="FromName">NH-07: the business an email to its staff is sent for; null for Complice's own emails.</param>
/// <param name="AttachmentFileKey">Roadmap #102: a file of the file store to attach (a signed contract), read when sent.</param>
public sealed record OutboxEmail(int EmailOutboxId, string ToAddress, string Subject, string? HtmlBody, string? TextBody, string? ListUnsubscribeUrl, string? JurisdictionCode = null, string? FromName = null,
    string? AttachmentFileKey = null, string? AttachmentName = null, string? AttachmentContentType = null);

/// <summary>Calls the [ops] outbox procedures used by the background sender (AD-9).</summary>
public sealed class OutboxData(SqlConnectionFactory connections)
{
    /// <summary>
    /// Claims due emails (status C). The rows are read by column name, never through a constructor: while a deploy has
    /// the code and the database briefly out of step (a column missing, added or of another type), the claimed rows are
    /// still read and sent, never left claimed with an error (quality loop round 2, LR2-02).
    /// </summary>
    public async Task<IReadOnlyList<OutboxEmail>> ClaimAsync(int batchSize = 20, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var reader = await connection.ExecuteReaderAsync(new CommandDefinition(
            "ops.EmailOutbox_Claim", new { BatchSize = batchSize },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return await ReadAsync(reader, cancellationToken);
    }

    /// <summary>LR2-02: one email per row, each column by its name; a column that is not there reads as null.</summary>
    public static async Task<IReadOnlyList<OutboxEmail>> ReadAsync(System.Data.Common.DbDataReader reader, CancellationToken cancellationToken = default)
    {
        var columns = Enumerable.Range(0, reader.FieldCount).ToDictionary(reader.GetName, i => i, StringComparer.OrdinalIgnoreCase);
        string? Text(string name) =>
            columns.TryGetValue(name, out var i) && !reader.IsDBNull(i) ? Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture) : null;
        var emails = new List<OutboxEmail>();
        while (await reader.ReadAsync(cancellationToken))
        {
            emails.Add(new OutboxEmail(
                Convert.ToInt32(reader.GetValue(columns["EmailOutboxId"]), System.Globalization.CultureInfo.InvariantCulture),
                Text("ToAddress") ?? "", Text("Subject") ?? "", Text("HtmlBody"), Text("TextBody"), Text("ListUnsubscribeUrl"),
                Text("JurisdictionCode")?.Trim(), Text("FromName"), Text("AttachmentFileKey"), Text("AttachmentName"), Text("AttachmentContentType")));
        }
        return emails;
    }

    public async Task MarkSentAsync(int emailOutboxId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            "ops.EmailOutbox_MarkSent", new { EmailOutboxId = emailOutboxId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    public async Task MarkFailedAsync(int emailOutboxId, string error, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            "ops.EmailOutbox_MarkFailed", new { EmailOutboxId = emailOutboxId, Error = error.Length > 1000 ? error[..1000] : error },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}

/// <summary>Wakes the background sender right away when an urgent email (a sign-in code) is queued.</summary>
public sealed class OutboxSignal
{
    private readonly SemaphoreSlim _signal = new(0, 1);

    public void Notify()
    {
        if (_signal.CurrentCount == 0)
        {
            try { _signal.Release(); } catch (SemaphoreFullException) { }
        }
    }

    /// <summary>Waits until notified or until the timeout passes.</summary>
    public Task WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) => _signal.WaitAsync(timeout, cancellationToken);
}
