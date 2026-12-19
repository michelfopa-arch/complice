using System.Data;
using Complice.Core.Data;
using Dapper;
using Microsoft.Extensions.Logging;

namespace Complice.Core.Deploys;

/// <summary>
/// "An update is in progress" (roadmap #115): the deploy raises it in the database (ops.DeployNotice) about a minute
/// before the web app restarts, and every page shows a banner. The answer is kept in memory for
/// <see cref="CacheFor"/>, so pages cost no query of their own. A database that fails or is slow never breaks a page:
/// the last known answer is used, which ends by itself when the notice expires.
/// </summary>
public sealed class DeployNotice(SqlConnectionFactory connections, ILogger<DeployNotice> logger, TimeProvider? time = null)
{
    public static readonly TimeSpan CacheFor = TimeSpan.FromSeconds(15);

    /// <summary>The longest a page waits for the database, once per <see cref="CacheFor"/>.</summary>
    public static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(2);

    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private readonly SemaphoreSlim _reading = new(1, 1);
    private long _readAgainAt;    // UTC ticks
    private long _activeUntil;    // UTC ticks; in the past = no update in progress

    /// <summary>True while an update is in progress. Never throws.</summary>
    public async Task<bool> IsActiveAsync()
    {
        // One request reads for everyone; the others use the last known answer without waiting.
        if (Now >= Volatile.Read(ref _readAgainAt) && _reading.Wait(0))
        {
            try
            {
                Volatile.Write(ref _readAgainAt, Now + CacheFor.Ticks);
                using var timeout = new CancellationTokenSource(ReadTimeout);
                var secondsLeft = await SecondsLeftAsync(timeout.Token).WaitAsync(ReadTimeout);
                Volatile.Write(ref _activeUntil, secondsLeft > 0 ? Now + TimeSpan.FromSeconds(secondsLeft).Ticks : 0);
            }
            catch (Exception ex)
            {
                // A warning, not an error: errors are emailed to the operator, and the health check already watches the database.
                logger.LogWarning(ex, "Could not read whether an update is in progress; using the last known answer.");
            }
            finally
            {
                _reading.Release();
            }
        }
        return Now < Volatile.Read(ref _activeUntil);
    }

    /// <summary>Ends the notice if it was raised before this app started, <paramref name="running"/> ago. True when it ended one.</summary>
    public async Task<bool> ClearAfterStartAsync(TimeSpan running, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var cleared = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "ops.DeployNotice_Clear", new { RunningSeconds = (int)Math.Ceiling(running.TotalSeconds) },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        Volatile.Write(ref _readAgainAt, 0);   // the next page reads the new answer
        return cleared > 0;
    }

    private long Now => _time.GetUtcNow().UtcTicks;

    private async Task<int> SecondsLeftAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "ops.DeployNotice_Get", commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}
