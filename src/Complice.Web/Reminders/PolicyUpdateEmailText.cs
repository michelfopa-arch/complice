using System.Globalization;
using System.Net;
using System.Text;
using Complice.Core.Policies;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Reminders;

/// <summary>
/// The policy update notice (roadmap #72) in the recipient's language: one email for the business, one section per
/// adopted policy whose template has a new version, with what changed and who will be asked to sign again.
/// </summary>
public static class PolicyUpdateEmailText
{
    /// <summary>Names listed in "who will be asked to sign again"; the rest are counted.</summary>
    public const int NamesShown = 15;

    public static (string Subject, string Html, string Text) Build(
        IStringLocalizer<SharedResource> t, string language, string businessName, string jurisdictionCode, IReadOnlyList<PolicyUpdateItem> items,
        string baseUrl, string? unsubscribeUrl = null)
    {
        var brand = Complice.Core.Email.EmailBrand.Color(jurisdictionCode);
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try
        {
            var app = $"{baseUrl.TrimEnd('/')}/{language}/app";
            var subject = t["PolUpdSubject", businessName].Value;
            var intro = t["PolUpdIntro", businessName].Value;
            var sections = items.Select(i => (
                Title: i.Title(language),
                Lines: new[]
                {
                    t["PolUpdItemVersions", i.AdoptedVersionLabel, i.AdoptedOn.ToLongText(), i.VersionLabel, i.PublishedOn.ToLongText()].Value,
                    t["PolUpdItemChanged", i.ChangeSummary(language) ?? t["UpdNoSummary"].Value].Value,
                    i.ToSign > 0 ? t["PolUpdItemSign", i.ToSign, Names(t, i.ToSignNames, i.ToSign)].Value : t["PolUpdItemNoneToSign"].Value,
                },
                LinkText: t["PolUpdItemLink"].Value,
                Link: $"{app}/policyupdate/{i.TemplateCode}")).ToList();
            var button = t["PolUpdButton"].Value;
            var footer = t["PolUpdFooter", businessName].Value;
            var stop = t["PolUpdStop"].Value;
            var manage = t["ReminderManage"].Value;
            var account = $"{app}/account#emails";

            var text = new StringBuilder().Append(intro).Append("\n\n");
            foreach (var s in sections)
            {
                text.Append(s.Title).Append('\n');
                foreach (var line in s.Lines) text.Append("- ").Append(line).Append('\n');
                text.Append(s.LinkText).Append(Cultures.Colon(language)).Append(s.Link).Append("\n\n");
            }
            text.Append(button).Append(Cultures.Colon(language)).Append(app).Append("/policies\n\n").Append(footer).Append('\n');
            if (unsubscribeUrl is not null) text.Append(stop).Append(Cultures.Colon(language)).Append(unsubscribeUrl).Append('\n');
            text.Append(manage).Append(Cultures.Colon(language)).Append(account).Append('\n');

            var html = new StringBuilder()
                .Append("<div style='font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:560px'>")
                .Append("<p>").Append(Encode(intro)).Append("</p>");
            foreach (var s in sections)
            {
                html.Append("<h3 style='font-size:15px;margin:18px 0 6px'>").Append(Encode(s.Title)).Append("</h3><ul style='padding-left:18px;margin:0'>");
                foreach (var line in s.Lines) html.Append("<li style='margin-bottom:4px'>").Append(Encode(line)).Append("</li>");
                html.Append("</ul><p style='margin:6px 0 0'><a style='color:").Append(brand).Append("' href='").Append(Encode(s.Link)).Append("'>")
                    .Append(Encode(s.LinkText)).Append("</a></p>");
            }
            html.Append("<p style='margin-top:18px'><a href='").Append(Encode(app + "/policies"))
                .Append("' style='display:inline-block;background:").Append(brand).Append(";color:#fff;padding:10px 18px;border-radius:6px;text-decoration:none'>")
                .Append(Encode(button)).Append("</a></p>")
                .Append("<p style='color:#5d6b75;font-size:13px'>").Append(Encode(footer)).Append("<br>");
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

    /// <summary>"Ana, Ben, Chloé" or, past <see cref="NamesShown"/>, "Ana, Ben, ... and 4 more".</summary>
    private static string Names(IStringLocalizer<SharedResource> t, IReadOnlyList<string> names, int count) =>
        count <= NamesShown
            ? string.Join(", ", names)
            : string.Join(", ", names.Take(NamesShown)) + " " + t["PolUpdWhoMore", count - NamesShown].Value;

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
