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
    public async Task<IReadOnlyList<OutboxEmail>> ClaimAsync(int batchSize = 20, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<OutboxEmail>(new CommandDefinition(
            "ops.EmailOutbox_Claim", new { BatchSize = batchSize },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return rows.AsList();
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
