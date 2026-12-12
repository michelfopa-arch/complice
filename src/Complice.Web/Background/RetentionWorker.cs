using Complice.Core.Account;
using Complice.Core.Email;

namespace Complice.Web.Background;

/// <summary>
/// Once a day, deletes personal data past its retention period (ops.Retention_Purge and the privacy policy),
/// and closed businesses whose 30 days are over (ClosedBusinessPurge).
/// </summary>
public sealed class RetentionWorker(RetentionData retention, ClosedBusinessPurge closed, ILogger<RetentionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);  // let the app finish starting
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var result = await retention.PurgeAsync(stoppingToken);
                    logger.LogInformation("Retention purge: {Result}.", result);
                    var businesses = await closed.RunAsync(stoppingToken);
                    if (businesses > 0) logger.LogInformation("Deleted {Count} closed businesses.", businesses);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError(ex, "Retention purge failed; trying again tomorrow.");
                }
                await Task.Delay(TimeSpan.FromDays(1), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
