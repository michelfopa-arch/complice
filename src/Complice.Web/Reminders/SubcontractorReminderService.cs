using System.Globalization;
using System.Net;
using System.Text;
using Complice.Core.Billing;
using Complice.Core.Email;
using Complice.Core.Jurisdictions;
using Complice.Core.Reminders;
using Complice.Core.Subcontractors;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Reminders;

/// <summary>
/// The reminder 14 days before a subcontractor document expires (roadmap #101), and the final notice on the day it
/// expires (Director, 2026-12-16): one email per notice for the business listing every document due, to each person
/// who keeps reminder emails on, in their language and from the province's address, like the policy update notice.
/// Each notice is recorded once per document, so it is never sent twice; a document replaced by a newer one of the same
/// kind gets neither; a business that turned reminders off, or whose plan has no reminders, is recorded with no email.
/// </summary>
public sealed class SubcontractorReminderService(
    SubcontractorData subcontractors, ReminderData reminders, BillingData billing, JurisdictionOptions jurisdictions, OutboxSignal outbox,
    IStringLocalizer<SharedResource> t)
{
    /// <summary>The number of emails queued, or null when nothing was due or another run did it.</summary>
    public async Task<int?> RunAsync(int tenantId, DateOnly? today = null, CancellationToken cancellationToken = default)
    {
        var notice = await subcontractors.NextReminderAsync(tenantId, today, cancellationToken);
        if (notice.Items.Count == 0) return null;
        var sendEmails = notice.Business is { RemindersEnabled: true }
            && (await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures == true;

        int? total = null;
        foreach (var group in notice.Items.GroupBy(i => i.Notice).OrderBy(g => g.Key == SubcontractorDocuments.NoticeExpired ? 0 : 1))
        {
            var queued = await RecordAsync(tenantId, notice.Business, group.Key, group.ToList(), sendEmails, cancellationToken);
            if (queued is { } n) total = (total ?? 0) + n;
        }
        if (total > 0) outbox.Notify();
        return total;
    }

    private async Task<int?> RecordAsync(int tenantId, SubcontractorReminderBusiness? businessOrNull, string kind,
        IReadOnlyList<SubcontractorReminderItem> items, bool sendEmails, CancellationToken cancellationToken)
    {
        var emails = new List<ReminderEmail>();
        if (sendEmails && businessOrNull is { } business)
        {
            if (!jurisdictions.BaseUrls.TryGetValue(business.JurisdictionCode, out var baseUrl))
            {
                throw new InvalidOperationException($"Jurisdictions:BaseUrls:{business.JurisdictionCode} is missing: reminder links need the site address.");
            }
            emails.AddRange((await reminders.RecipientsAsync(tenantId, cancellationToken))
                .Where(r => r.WeeklyReminders)
                .Select(r =>
                {
                    var language = Cultures.IsSupported(r.PreferredCulture) ? r.PreferredCulture : business.PreferredCulture;
                    var unsubscribe = $"{baseUrl.TrimEnd('/')}/{language}/email-preferences/{r.EmailPrefsToken}";
                    var (subject, html, text) = SubcontractorReminderText.Build(t, language, business.LegalName, business.JurisdictionCode, items, baseUrl, unsubscribe, kind);
                    return new ReminderEmail(r.Email, subject, html, text, unsubscribe);
                }));
        }

        return await subcontractors.RecordReminderAsync(tenantId, businessOrNull?.JurisdictionCode,
            items.Select(i => i.ContractorDocumentId).ToList(), emails, cancellationToken: cancellationToken, notice: kind);
    }
}

/// <summary>The subcontractor reminder email in the recipient's language. Dates and kinds only: no wording on what the
/// documents prove. <c>notice</c>: "expiring" (14 days before) or "expired" (the final notice, its own texts "SubRemExpired…").</summary>
public static class SubcontractorReminderText
{
    public static (string Subject, string Html, string Text) Build(
        IStringLocalizer<SharedResource> t, string language, string businessName, string jurisdictionCode,
        IReadOnlyList<SubcontractorReminderItem> items, string baseUrl, string? unsubscribeUrl = null, string notice = SubcontractorDocuments.NoticeExpiring)
    {
        var brand = EmailBrand.Color(jurisdictionCode);
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try
        {
            var app = $"{baseUrl.TrimEnd('/')}/{language}/app";
            var page = $"{app}/subcontractors";
            var prefix = notice == SubcontractorDocuments.NoticeExpired ? "SubRemExpired" : "SubRem";
            var subject = t[prefix + "Subject", businessName].Value;
            var intro = t[prefix + "Intro", businessName].Value;
            var lines = items.Select(i => t[prefix + "Item", i.ContractorName, DocName(t, i.DocTypeCode, i.Label), i.ExpiresOn.ToLongText()].Value).ToList();
            var next = t[prefix + "Next"].Value;
            var button = t["SubRemButton"].Value;
            var stop = t["PolUpdStop"].Value;
            var manage = t["ReminderManage"].Value;
            var account = $"{app}/account#emails";

            var text = new StringBuilder().Append(intro).Append("\n\n");
            foreach (var line in lines) text.Append("- ").Append(line).Append('\n');
            text.Append('\n').Append(next).Append("\n\n").Append(button).Append(Cultures.Colon(language)).Append(page).Append("\n\n");
            if (unsubscribeUrl is not null) text.Append(stop).Append(Cultures.Colon(language)).Append(unsubscribeUrl).Append('\n');
            text.Append(manage).Append(Cultures.Colon(language)).Append(account).Append('\n');

            var html = new StringBuilder()
                .Append("<div style='font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:560px'>")
                .Append("<p>").Append(Encode(intro)).Append("</p><ul style='padding-left:18px'>");
            foreach (var line in lines) html.Append("<li style='margin-bottom:4px'>").Append(Encode(line)).Append("</li>");
            html.Append("</ul><p>").Append(Encode(next)).Append("</p>")
                .Append("<p style='margin-top:18px'><a href='").Append(Encode(page))
                .Append("' style='display:inline-block;background:").Append(brand).Append(";color:#fff;padding:10px 18px;border-radius:6px;text-decoration:none'>")
                .Append(Encode(button)).Append("</a></p>")
                .Append("<p style='color:#5d6b75;font-size:13px'>");
            if (unsubscribeUrl is not null)
                html.Append("<a style='color:#5d6b75' href='").Append(Encode(unsubscribeUrl)).Append("'>").Append(Encode(stop)).Append("</a> · ");
            html.Append("<a style='color:#5d6b75' href='").Append(Encode(account)).Append("'>").Append(Encode(manage)).Append("</a></p></div>");

            return (subject, html.ToString(), text.ToString());
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }

    /// <summary>A document's name as the owner sees it: the name they gave an "other" document, else the kind's name.</summary>
    public static string DocName(IStringLocalizer t, string code, string? label) =>
        code == SubcontractorDocuments.Other && !string.IsNullOrWhiteSpace(label) ? label : t[$"SubDoc_{code}"].Value;

    /// <summary>The document's name in <paramref name="language"/>, whatever the current culture (the calendar has both).</summary>
    public static string DocName(IStringLocalizer t, SubcontractorExpiry expiry, string language)
    {
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try { return DocName(t, expiry.DocTypeCode, expiry.Label); }
        finally { (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture); }
    }

    /// <summary>QA pre-pilot m-06: the calendar (page and feed) with the subcontractors' document expiry dates.</summary>
    public static Complice.Core.Calendar.ComplianceCalendar WithSubcontractors(
        this Complice.Core.Calendar.ComplianceCalendar calendar, IStringLocalizer t, SubcontractorSnapshot snapshot, DateOnly today) =>
        calendar.WithSubcontractors(today, snapshot.Expiries(today), (e, language) => DocName(t, e, language));

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
