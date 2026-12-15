using Complice.Core.Email;

namespace Complice.Web.Background;

/// <summary>
/// The only component that sends email (AD-9). Wakes when a sign-in code is queued,
/// and at least once a minute for retries and other emails.
/// </summary>
public sealed class EmailOutboxWorker(
    OutboxData outbox, OutboxSignal signal, IEmailSender sender, EmailOptions options, ILogger<EmailOutboxWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SendDueAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Email outbox run failed; retrying at the next run.");
            }

            try
            {
                await signal.WaitAsync(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task SendDueAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var batch = await outbox.ClaimAsync(cancellationToken: cancellationToken);
            if (batch.Count == 0) return;

            foreach (var email in batch)
            {
                try
                {
                    await sender.SendAsync(new EmailMessage(email.ToAddress, email.Subject, email.HtmlBody ?? "", email.TextBody ?? "", email.ListUnsubscribeUrl, options.FromFor(email.JurisdictionCode),
                        options.SenderNameFor(email.FromName)), cancellationToken);
                    await outbox.MarkSentAsync(email.EmailOutboxId, cancellationToken);
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "Email {EmailOutboxId} failed to send.", email.EmailOutboxId);
                    await outbox.MarkFailedAsync(email.EmailOutboxId, ex.Message, cancellationToken);
                }
            }
        }
    }
}
