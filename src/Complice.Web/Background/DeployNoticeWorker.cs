using System.Diagnostics;
using Complice.Core.Deploys;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Complice.Web.Background;

/// <summary>
/// Roadmap item 115: the newly started app ends the "update in progress" notice itself once its own health check answers
/// Healthy, so the deploy needs no second connection to the database. The same happens after a rollback, since the
/// previous package starts again. Runs once per start, then stops.
/// </summary>
public sealed class DeployNoticeWorker(DeployNotice notice, HealthCheckService health, ILogger<DeployNoticeWorker> logger) : BackgroundService
{
    /// <summary>Between two tries while the app is not healthy yet.</summary>
    private static readonly TimeSpan Retry = TimeSpan.FromSeconds(5);

    /// <summary>Healthy, but visitors may still be sent to the old app for a moment while the platform switches over.</summary>
    private static readonly TimeSpan SwitchOver = TimeSpan.FromSeconds(20);

    /// <summary>The notice expires by itself after 15 minutes: nothing is left to end after that.</summary>
    private static readonly TimeSpan GiveUpAfter = TimeSpan.FromMinutes(15);

    private readonly Stopwatch _running = Stopwatch.StartNew();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (_running.Elapsed < GiveUpAfter)
            {
                await Task.Delay(Retry, stoppingToken);
                try
                {
                    if ((await health.CheckHealthAsync(stoppingToken)).Status != HealthStatus.Healthy) continue;
                    await Task.Delay(SwitchOver, stoppingToken);
                    if (await notice.ClearAfterStartAsync(_running.Elapsed, stoppingToken))
                        logger.LogInformation("Update finished: the notice on the pages is ended.");
                    return;
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "Could not end the update notice; trying again.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
