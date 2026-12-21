using System.Globalization;
using System.Net;
using System.Text;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Signing;

/// <summary>Why the "read and sign" email goes (roadmap #87): the owner asked, an automatic reminder (slice G), or the
/// person asked for a new link from an expired one (slice G). Only the subject and the first lines differ.</summary>
public enum SigningEmailKind { Request, Reminder, Renew }

/// <summary>
/// The "read and sign" email (roadmap #87): one per person, in the employee's language, listing every policy they have
/// to sign, with one button to the per-person link and an estimate of the time it takes.
/// </summary>
public static class SigningBundleEmail
{
    /// <summary>Reading speed used for the estimate, in words a minute.</summary>
    public const int WordsPerMinute = 200;

    /// <summary>Seconds counted for each quiz question.</summary>
    public const int SecondsPerQuestion = 20;

    /// <summary>Whole minutes to read <paramref name="words"/> words and answer <paramref name="questions"/> questions, at least 1.</summary>
    public static int Minutes(int words, int questions) =>
        Math.Max(1, (int)Math.Ceiling(words / (double)WordsPerMinute + questions * SecondsPerQuestion / 60.0));

    /// <summary>Words in a text, as the estimate counts them.</summary>
    public static int Words(string text) => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    public static (string Subject, string Html, string Text) Build(
        IStringLocalizer<SharedResource> t, string language, string jurisdictionCode, string businessName, string employeeName,
        IReadOnlyList<string> titles, int minutes, string link, SigningEmailKind kind = SigningEmailKind.Request, bool withTraining = false)
    {
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        var brand = Complice.Core.Email.EmailBrand.Color(jurisdictionCode);
        try
        {
            var (subjectKey, introKey) = kind switch
            {
                SigningEmailKind.Reminder => ("StaffReminderEmailSubject", "StaffReminderEmailIntro"),
                SigningEmailKind.Renew => ("RenewEmailSubject", "RenewEmailIntro"),
                _ => ("SignBundleEmailSubject", "SignBundleEmailIntro"),
            };
            // Roadmap #39: the link also has trainings to take: "things to do", not "policies to sign".
            if (withTraining) (subjectKey, introKey) = (subjectKey + "Steps", introKey + "Steps");
            var subject = t[subjectKey, businessName, titles.Count].Value;
            var hello = t["PackEmailHello", employeeName].Value;
            var intro = t[introKey, businessName, titles.Count, minutes].Value;
            var button = t["SignEmailButton"].Value;
            var expires = t["SignEmailExpires"].Value;
            var footer = t["SignEmailFooter", businessName].Value;

            var text = new StringBuilder().Append(hello).Append("\n\n").Append(intro).Append("\n\n");
            foreach (var title in titles) text.Append("- ").Append(title).Append('\n');
            text.Append('\n').Append(button).Append(Cultures.Colon(language)).Append(link).Append("\n\n")
                .Append(expires).Append("\n\n").Append(footer).Append('\n');

            var html = new StringBuilder()
                .Append("<div style='font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:520px'>")
                .Append("<p>").Append(Encode(hello)).Append("</p><p>").Append(Encode(intro)).Append("</p>")
                .Append("<ul style='padding-left:18px;margin:0 0 12px'>");
            foreach (var title in titles) html.Append("<li style='margin-bottom:4px'>").Append(Encode(title)).Append("</li>");
            html.Append("</ul>")
                .Append("<p><a href='").Append(Encode(link)).Append("' style='").Append(Complice.Core.Email.EmailBrand.ButtonStyle(jurisdictionCode)).Append("'>")
                .Append(Encode(button)).Append("</a></p>")
                .Append("<p style='font-size:13px'><a style='color:").Append(brand).Append("' href='").Append(Encode(link)).Append("'>").Append(Encode(link)).Append("</a></p>")
                .Append("<p style='color:#5d6b75;font-size:13px'>").Append(Encode(expires)).Append("<br>").Append(Encode(footer)).Append("</p></div>");
            return (subject, html.ToString(), text.ToString());
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
