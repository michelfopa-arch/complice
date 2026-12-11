using Complice.Core.Email;
using Complice.Core.Jurisdictions;
using Complice.Core.News;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.News;

public sealed record IssueRun(string Jurisdiction, string Slug, int Recipients);

/// <summary>
/// Emails each news item marked "send" to confirmed subscribers, once. Only items published in the last
/// <see cref="NewsletterOptions.SendWithinDays"/> days go out, so a new database never sends old items.
/// </summary>
public sealed class NewsletterService(
    NewsLibrary library, NewsletterData data, NewsletterOptions options, JurisdictionOptions jurisdictions,
    OutboxSignal outbox, IStringLocalizer<SharedResource> t, ILogger<NewsletterService> logger)
{
    public async Task<IReadOnlyList<IssueRun>> SendDueAsync(DateOnly today, CancellationToken cancellationToken)
    {
        if (!options.IsReady)
        {
            logger.LogWarning("Newsletter not sent: Newsletter:MailingAddress is not set (the anti-spam law asks for it in every email).");
            return [];
        }

        var runs = new List<IssueRun>();
        foreach (var item in library.All.Where(i => IsDue(i, today, options.SendWithinDays)))
        {
            if (!jurisdictions.BaseUrls.TryGetValue(item.Jurisdiction, out var baseUrl))
            {
                logger.LogWarning("News item {Slug} not sent: Jurisdictions:BaseUrls:{Jurisdiction} is missing.", item.Slug, item.Jurisdiction);
                continue;
            }

            var en = NewsletterEmails.Issue(t, options, item, "en", baseUrl);
            var fr = NewsletterEmails.Issue(t, options, item, "fr", baseUrl);
            var recipients = await data.QueueIssueAsync(item.Jurisdiction, item.Slug, en, fr, cancellationToken);
            if (recipients is null) continue;  // sent before

            logger.LogInformation("News item {Slug} queued for {Recipients} subscriber(s).", item.Slug, recipients);
            runs.Add(new IssueRun(item.Jurisdiction, item.Slug, recipients.Value));
        }
        if (runs.Any(r => r.Recipients > 0)) outbox.Notify();
        return runs;
    }

    public static bool IsDue(NewsItem item, DateOnly today, int sendWithinDays) =>
        item.Send && item.Published <= today && item.Published >= today.AddDays(-sendWithinDays);
}
