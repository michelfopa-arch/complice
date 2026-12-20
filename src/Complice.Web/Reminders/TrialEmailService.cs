using Complice.Core.Auth;
using Complice.Core.Billing;
using Complice.Core.Email;
using Complice.Core.Jurisdictions;
using Complice.Core.News;
using Complice.Core.Reminders;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Reminders;

/// <summary>Sends the trial email due for a business, if any (roadmap #50), to its owners who keep reminder emails on, with the "stop these emails" link like the other non-essential emails.</summary>
public sealed class TrialEmailService(
    TrialEmailData trialEmails, ReminderData reminders, ChecklistData checklists, ObligationData obligations,
    JurisdictionOptions jurisdictions, NewsletterOptions sender, OutboxSignal outbox, IStringLocalizer<SharedResource> t)
{
    /// <summary>The code of the email queued, or null when none was due.</summary>
    public async Task<string?> RunAsync(int tenantId, DateTime? nowUtc = null, CancellationToken cancellationToken = default)
    {
        if (await trialEmails.NextAsync(tenantId, nowUtc, cancellationToken) is not { } due) return null;
        if (!jurisdictions.BaseUrls.TryGetValue(due.JurisdictionCode, out var baseUrl))
        {
            throw new InvalidOperationException($"Jurisdictions:BaseUrls:{due.JurisdictionCode} is missing: trial email links need the site address.");
        }

        Checklist? checklist = await checklists.GetAsync(tenantId, cancellationToken);
        var open = due.EmailCode == "day7"
            ? (await obligations.ForTenantAsync(tenantId, cancellationToken: cancellationToken)).Count(o => !o.IsDone)
            : 0;

        var emails = (await reminders.RecipientsAsync(tenantId, cancellationToken))
            .Where(r => r.Role == UserRoles.Owner && r.WeeklyReminders)
            .Select(r =>
            {
                var language = Cultures.IsSupported(r.PreferredCulture) ? r.PreferredCulture : due.PreferredCulture;
                var unsubscribe = $"{baseUrl.TrimEnd('/')}/{language}/email-preferences/{r.EmailPrefsToken}";
                var (subject, html, text) = TrialEmailText.Build(t, language, due.EmailCode, due.LegalName, due.TrialEndsUtc, checklist, open, baseUrl, due.JurisdictionCode, unsubscribe, sender);
                return new TrialEmailMessage(r.Email, subject, html, text, unsubscribe);
            })
            .ToList();

        var queued = await trialEmails.RecordAsync(tenantId, due.EmailCode, due.JurisdictionCode, emails, nowUtc, cancellationToken);
        if (queued is null) return null;
        if (queued > 0) outbox.Notify();
        return due.EmailCode;
    }
}
