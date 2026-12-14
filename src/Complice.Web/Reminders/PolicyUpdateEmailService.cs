using Complice.Core.Email;
using Complice.Core.Jurisdictions;
using Complice.Core.Policies;
using Complice.Core.Reminders;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Reminders;

/// <summary>
/// Tells a business when templates it adopted have a new version (roadmap #72): one email for all its affected
/// policies, to each person who keeps reminder emails on, in their language and from the province's address.
/// Every version checked is recorded, so the notice never goes twice; a business that turned reminders off is
/// recorded with no email.
/// </summary>
public sealed class PolicyUpdateEmailService(
    PolicyUpdateEmailData notices, ReminderData reminders, JurisdictionOptions jurisdictions, OutboxSignal outbox,
    IStringLocalizer<SharedResource> t)
{
    /// <summary>The number of emails queued, or null when there was nothing to check or another run did it.</summary>
    public async Task<int?> RunAsync(int tenantId, DateOnly? today = null, CancellationToken cancellationToken = default)
    {
        var notice = await notices.NextAsync(tenantId, today, cancellationToken);
        if (notice.CheckedVersionIds.Count == 0) return null;

        var emails = new List<ReminderEmail>();
        if (notice.Business is { RemindersEnabled: true } business && !notice.IsEmpty)
        {
            if (!jurisdictions.BaseUrls.TryGetValue(business.JurisdictionCode, out var baseUrl))
            {
                throw new InvalidOperationException($"Jurisdictions:BaseUrls:{business.JurisdictionCode} is missing: policy update links need the site address.");
            }
            emails.AddRange((await reminders.RecipientsAsync(tenantId, cancellationToken))
                .Where(r => r.WeeklyReminders)
                .Select(r =>
                {
                    var language = Cultures.IsSupported(r.PreferredCulture) ? r.PreferredCulture : business.PreferredCulture;
                    var unsubscribe = $"{baseUrl.TrimEnd('/')}/{language}/email-preferences/{r.EmailPrefsToken}";
                    var (subject, html, text) = PolicyUpdateEmailText.Build(
                        t, language, business.LegalName, business.JurisdictionCode, notice.Items, baseUrl, unsubscribe);
                    return new ReminderEmail(r.Email, subject, html, text, unsubscribe);
                }));
        }

        var queued = await notices.RecordAsync(
            tenantId, notice.Business?.JurisdictionCode, notice.CheckedVersionIds,
            notice.Items.Select(i => i.TemplateVersionId).ToHashSet(), emails, cancellationToken: cancellationToken);
        if (queued > 0) outbox.Notify();
        return queued;
    }
}
