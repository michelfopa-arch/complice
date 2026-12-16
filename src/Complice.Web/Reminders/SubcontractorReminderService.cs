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
/// The reminder 14 days before a subcontractor document expires (roadmap #101): one email for the business listing
/// every document due, to each person who keeps reminder emails on, in their language and from the province's address,
/// like the policy update notice. Each document is recorded once, so it is never reminded twice; a business that
/// turned reminders off, or whose plan has no reminders, is recorded with no email.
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

        var emails = new List<ReminderEmail>();
        if (notice.Business is { RemindersEnabled: true } business
            && (await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures == true)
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
                    var (subject, html, text) = SubcontractorReminderText.Build(t, language, business.LegalName, business.JurisdictionCode, notice.Items, baseUrl, unsubscribe);
                    return new ReminderEmail(r.Email, subject, html, text, unsubscribe);
                }));
        }

        var queued = await subcontractors.RecordReminderAsync(tenantId, notice.Business?.JurisdictionCode,
            notice.Items.Select(i => i.ContractorDocumentId).ToList(), emails, cancellationToken: cancellationToken);
        if (queued > 0) outbox.Notify();
        return queued;
    }
}

/// <summary>The subcontractor reminder email in the recipient's language. Dates and kinds only: no wording on what the documents prove.</summary>
public static class SubcontractorReminderText
{
    public static (string Subject, string Html, string Text) Build(
        IStringLocalizer<SharedResource> t, string language, string businessName, string jurisdictionCode,
        IReadOnlyList<SubcontractorReminderItem> items, string baseUrl, string? unsubscribeUrl = null)
    {
        var brand = EmailBrand.Color(jurisdictionCode);
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try
        {
            var app = $"{baseUrl.TrimEnd('/')}/{language}/app";
            var page = $"{app}/subcontractors";
            var subject = t["SubRemSubject", businessName].Value;
            var intro = t["SubRemIntro", businessName].Value;
            var lines = items.Select(i => t["SubRemItem", i.ContractorName, t[$"SubDoc_{i.DocTypeCode}"].Value, i.ExpiresOn.ToLongText()].Value).ToList();
            var next = t["SubRemNext"].Value;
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

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
