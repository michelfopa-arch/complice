using Complice.Core.Email;

namespace Complice.Web.Background;

/// <summary>Once a day, deletes personal data past its retention period (see ops.Retention_Purge and the privacy policy).</summary>
public sealed class RetentionWorker(RetentionData retention, ILogger<RetentionWorker> logger) : BackgroundService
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
