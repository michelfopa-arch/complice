using System.Globalization;
using System.Net;
using System.Text;
using Complice.Core.Email;
using Complice.Core.News;
using Complice.Core.Tenants;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Reminders;

/// <summary>
/// The three trial emails (roadmap #50) in the owner's language, with links back to the app, in the business's
/// province colour (EmailBrand: Québec terracotta, Ontario teal; QA2-002).
/// </summary>
public static class TrialEmailText
{
    /// <param name="checklist">What the business has done: the welcome and day 7 list only the steps left (QA2-012).</param>
    /// <param name="openObligations">Obligations not done yet (day 7).</param>
    /// <param name="jurisdictionCode">The business's province ("ON", "QC"): the colour of the button and links.</param>
    /// <param name="unsubscribeUrl">The owner's "stop these emails" link (email preferences), as in the other non-essential emails.</param>
    /// <param name="sender">Who sends it. The anti-spam Act (S.C. 2010, c. 23, s. 6(2)) and SOR/2012-36, s. 2 ask a commercial
    /// email for the sender's name and mailing address. Without an address, the last email stays a notice about the
    /// account: no "See the plans" button.</param>
    public static (string Subject, string Html, string Text) Build(
        IStringLocalizer<SharedResource> t, string language, string emailCode, string businessName, DateTime trialEndsUtc,
        Checklist? checklist, int openObligations, string baseUrl, string jurisdictionCode, string? unsubscribeUrl = null,
        NewsletterOptions? sender = null)
    {
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try
        {
            var app = $"{baseUrl.TrimEnd('/')}/{language}/app";
            var endsOn = OntarioClock.FromUtc(trialEndsUtc).ToLongText();
            var links = new Dictionary<string, string>
            {
                // Quality loop round 2 (UI): each link lands where the step is done: the first policy's form, the
                // employees list, and "Signatures by person" with its one send button (it opened the policies list).
                ["adopt"] = $"{app}/policies?start=true", ["employees"] = $"{app}/employees", ["sign"] = $"{app}/signatures",
            };
            var steps = (checklist?.Steps ?? []).Where(s => s.Code != "answer").ToList();
            var brand = EmailBrand.Color(jurisdictionCode);

            string subject, intro;
            var paragraphs = new List<string>();
            var items = new List<(string Text, string Link)>();
            var (button, buttonLink) = (t["TrialOpenButton"].Value, app);
            switch (emailCode)
            {
                case "welcome":
                    subject = t["TrialWelcomeSubject", businessName];
                    intro = t["TrialWelcomeIntro", businessName, endsOn];
                    // QA2-012: the worker may send it after the owner has started: only the steps left are listed.
                    items.AddRange(steps.Where(s => !s.Done).Select(s => (t["ChecklistStep_" + s.Code].Value, links[s.Code])));
                    if (items.Count > 0) intro += " " + t["TrialWelcomeStepsLeft"].Value;
                    else paragraphs.Add(t["TrialDay7AllDone", businessName]);
                    break;
                case "day7":
                    subject = t["TrialDay7Subject", businessName];
                    intro = t["TrialDay7Intro", businessName, endsOn];
                    items.AddRange(steps.Where(s => !s.Done).Select(s => (t["ChecklistStep_" + s.Code].Value, links[s.Code])));
                    if (openObligations > 0) items.Add((t["TrialDay7Open", openObligations].Value, app));
                    if (items.Count == 0) paragraphs.Add(t["TrialDay7AllDone", businessName]);
                    break;
                default:
                    subject = t["TrialEndingSubject", endsOn];
                    intro = t["TrialEndingIntro", businessName, endsOn];
                    paragraphs.Add(t["TrialEndingFree"]);
                    if (sender is { IsReady: true }) (button, buttonLink) = (t["TrialEndingButton"].Value, $"{app}/billing");
                    break;
            }
            var footer = t["TrialFooter", businessName].Value;
            var stop = t["PolUpdStop"].Value;
            var manage = t["ReminderManage"].Value;
            var account = $"{app}/account#emails";
            var from = string.Join(" · ", new[] { sender?.SenderName ?? "Complice", sender?.MailingAddress, $"{baseUrl.TrimEnd('/')}/{language}" }
                .Where(p => !string.IsNullOrWhiteSpace(p)));

            var text = new StringBuilder().Append(intro).Append("\n\n");
            foreach (var (item, link) in items) text.Append("- ").Append(item).Append("\n  ").Append(link).Append('\n');
            if (items.Count > 0) text.Append('\n');
            foreach (var paragraph in paragraphs) text.Append(paragraph).Append("\n\n");
            text.Append(button).Append(Cultures.Colon(language)).Append(buttonLink).Append("\n\n").Append(footer).Append('\n');
            if (unsubscribeUrl is not null) text.Append(stop).Append(Cultures.Colon(language)).Append(unsubscribeUrl).Append('\n');
            text.Append(manage).Append(Cultures.Colon(language)).Append(account).Append('\n').Append(from).Append('\n');

            var html = new StringBuilder()
                .Append("<div style='font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:560px'>")
                .Append("<p>").Append(Encode(intro)).Append("</p>");
            if (items.Count > 0)
            {
                html.Append("<ul style='padding-left:18px'>");
                foreach (var (item, link) in items)
                    html.Append("<li style='margin:4px 0'><a style='color:").Append(brand).Append("' href='").Append(Encode(link)).Append("'>").Append(Encode(item)).Append("</a></li>");
                html.Append("</ul>");
            }
            foreach (var paragraph in paragraphs) html.Append("<p>").Append(Encode(paragraph)).Append("</p>");
            html.Append("<p><a href='").Append(Encode(buttonLink))
                .Append("' style='").Append(EmailBrand.ButtonStyle(jurisdictionCode)).Append("'>")
                .Append(Encode(button)).Append("</a></p>")
                .Append("<p style='font-size:12px;color:#5b6b75'>").Append(Encode(footer)).Append("<br>");
            if (unsubscribeUrl is not null)
                html.Append("<a style='color:#5b6b75' href='").Append(Encode(unsubscribeUrl)).Append("'>").Append(Encode(stop)).Append("</a> · ");
            html.Append("<a style='color:#5b6b75' href='").Append(Encode(account)).Append("'>").Append(Encode(manage)).Append("</a><br>").Append(Encode(from)).Append("</p></div>");
            return (subject, html.ToString(), text.ToString());
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
