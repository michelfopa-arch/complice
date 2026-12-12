using Complice.Core.Admin;
using Complice.Core.Email;
using Complice.Core.Jurisdictions;
using Complice.Core.Monitoring;

namespace Complice.Web.Background;

/// <summary>
/// Roadmap #19. Every few seconds saves the errors the app logged (ops.AppError); every minute saves tool-use counts
/// (ops.UsageDaily) and emails Operator:Emails about new errors, or errors back after being marked fixed, at most
/// once an hour per kind of error. Its own failures are logged as warnings, so they never feed the error log.
/// </summary>
public sealed class MonitoringWorker(
    ErrorQueue errors, UsageCounter usage, MonitoringData data, OperatorOptions operators, JurisdictionOptions jurisdictions,
    OutboxSignal outbox, ILogger<MonitoringWorker> logger) : BackgroundService
{
    public static readonly TimeSpan ErrorInterval = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan MinuteInterval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var nextMinute = DateTime.UtcNow + MinuteInterval;
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(ErrorInterval, stoppingToken);
                await SaveErrorsAsync(stoppingToken);
                if (DateTime.UtcNow < nextMinute) continue;
                nextMinute = DateTime.UtcNow + MinuteInterval;
                await SaveUsageAsync(stoppingToken);
                await AlertAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        // Keep what was gathered since the last save.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await SaveErrorsAsync(timeout.Token);
        await SaveUsageAsync(timeout.Token);
    }

    internal async Task SaveErrorsAsync(CancellationToken cancellationToken)
    {
        var batch = errors.Drain();
        if (batch.Count == 0) return;
        try
        {
            await data.RecordErrorsAsync(batch, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Could not save {Count} logged errors; they are dropped.", batch.Count);
        }
    }

    internal async Task SaveUsageAsync(CancellationToken cancellationToken)
    {
        var batch = usage.Drain();
        if (batch.Count == 0) return;
        try
        {
            await data.AddUsageAsync(batch, cancellationToken);
        }
        catch (Exception ex)
        {
            usage.Restore(batch);
            if (!cancellationToken.IsCancellationRequested)
                logger.LogWarning(ex, "Could not save usage counts; trying again in a minute.");
        }
    }

    internal async Task AlertAsync(CancellationToken cancellationToken)
    {
        var to = operators.Emails.Select(e => e.Trim()).Where(e => e.Contains('@')).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (to.Count == 0) return;
        try
        {
            var due = await data.ErrorsToAlertAsync(cancellationToken);
            if (due.Count == 0) return;
            var email = ErrorAlertEmail.Build(due, AdminUrl());
            if (await data.QueueAlertAsync(to, due.Select(e => e.AppErrorId), email, cancellationToken) > 0) outbox.Notify();
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Could not queue the error alert email; trying again in a minute.");
        }
    }

    private string? AdminUrl() =>
        jurisdictions.BaseUrls.TryGetValue(jurisdictions.Default, out var baseUrl) ? $"{baseUrl.TrimEnd('/')}/en/admin#errors" : null;
}
