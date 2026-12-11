using Complice.Web.Localization;
using Complice.Web.News;

namespace Complice.Web.Background;

/// <summary>
/// Sends new "What changed in Ontario law" items to subscribers. Every half hour during the day in Toronto
/// (8 am to 6 pm). Safe with several app instances: news.Issue_Queue lets only one send an item.
/// </summary>
public sealed class NewsletterWorker(NewsletterService service, ILogger<NewsletterWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);  // let the app finish starting
            while (!stoppingToken.IsCancellationRequested)
            {
                if (OntarioClock.Now.Hour is >= 8 and <= 17)
                {
                    try
                    {
                        await service.SendDueAsync(OntarioClock.Today, stoppingToken);
                    }
                    catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                    {
                        logger.LogError(ex, "Newsletter run failed; trying again at the next run.");
                    }
                }
                await Task.Delay(Interval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
