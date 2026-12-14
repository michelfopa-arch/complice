using System.Globalization;
using System.Net;
using System.Text;
using Complice.Core.Email;
using Complice.Core.News;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.News;

/// <summary>
/// The newsletter emails, in the reader's language. Every one names the sender, gives the mailing address and the site,
/// and (for issues) carries an unsubscribe link, as Canada's anti-spam law asks.
/// </summary>
public static class NewsletterEmails
{
    private const string Style = "font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:560px";

    /// <summary>The address of an unsubscribe page, with the token placeholder the database fills in for each person.</summary>
    public static string UnsubscribeUrl(string baseUrl, string language, string token = NewsletterData.TokenPlaceholder) =>
        $"{baseUrl.TrimEnd('/')}/{language}/news/unsubscribe/{token}";

    public static EmailMessage Confirmation(
        IStringLocalizer<SharedResource> t, NewsletterOptions options, string language, string email, string confirmUrl, string siteUrl,
        string jurisdictionCode)
    {
        using var _ = new LanguageScope(language);
        var subject = t["NlConfirmSubject"].Value;
        var intro = t["NlConfirmIntro"].Value;
        var action = t["NlConfirmAction"].Value;
        var button = t["NlConfirmButton"].Value;
        var ignore = t["NlConfirmIgnore"].Value;
        var sender = Sender(options, siteUrl);

        var text = $"{intro}\n\n{action}\n{confirmUrl}\n\n{ignore}\n\n--\n{sender}\n";
        var html = new StringBuilder()
            .Append("<div style='").Append(Style).Append("'>")
            .Append("<p>").Append(Encode(intro)).Append("</p>")
            .Append("<p>").Append(Encode(action)).Append("</p>")
            .Append("<p><a style='").Append(EmailBrand.ButtonStyle(jurisdictionCode)).Append("' href='")
            .Append(Encode(confirmUrl)).Append("'>").Append(Encode(button)).Append("</a></p>")
            .Append("<p style='color:#55646c'>").Append(Encode(ignore)).Append("</p>")
            .Append("<p style='color:#55646c;font-size:12px;border-top:1px solid #e2e8e6;padding-top:10px'>").Append(Encode(sender)).Append("</p>")
            .Append("</div>")
            .ToString();
        return new EmailMessage(email, subject, html, text);
    }

    /// <summary>One news item as a newsletter, for every subscriber of one language (the token is filled in per person).</summary>
    public static IssueText Issue(IStringLocalizer<SharedResource> t, NewsletterOptions options, NewsItem item, string language, string baseUrl)
    {
        using var _ = new LanguageScope(language);
        var site = baseUrl.TrimEnd('/');
        var content = item.Text(language);
        var link = $"{site}/{language}/news/{item.SlugFor(language)}";
        var unsubscribe = UnsubscribeUrl(site, language);
        var dateLine = t[item.Kind == "deadline" ? "NewsDeadline" : "NewsEffective", item.Date.ToLongText()].Value;
        var stepsTitle = t["NewsStepsTitle"].Value;
        var readMore = t["NlReadMore"].Value;
        var why = InProvince(t, "NlWhy", item.Jurisdiction);  // sent in the background: no request names the province
        var stop = t["NlUnsubscribe"].Value;
        var sender = Sender(options, $"{site}/{language}/news");
        var disclaimer = t["PublicDisclaimer"].Value;
        var colon = language == "fr" ? " : " : ": ";  // French puts a space before the colon

        var text = new StringBuilder().Append(content.Title).Append('\n').Append(dateLine).Append("\n\n");
        foreach (var paragraph in content.Body) text.Append(paragraph).Append("\n\n");
        text.Append(stepsTitle).Append('\n');
        foreach (var step in content.Steps) text.Append("- ").Append(step).Append('\n');
        text.Append('\n').Append(readMore).Append(colon).Append(link).Append("\n\n")
            .Append(disclaimer).Append("\n\n--\n").Append(why).Append('\n').Append(stop).Append(colon).Append(unsubscribe).Append('\n')
            .Append(sender).Append('\n');

        var html = new StringBuilder()
            .Append("<div style='").Append(Style).Append("'>")
            .Append("<h2 style='font-size:18px;margin:0 0 4px'>").Append(Encode(content.Title)).Append("</h2>")
            .Append("<p style='color:#55646c;margin:0 0 14px'>").Append(Encode(dateLine)).Append("</p>");
        foreach (var paragraph in content.Body) html.Append("<p>").Append(Encode(paragraph)).Append("</p>");
        html.Append("<h3 style='font-size:15px;margin:18px 0 6px'>").Append(Encode(stepsTitle)).Append("</h3><ul style='padding-left:18px;margin:0'>");
        foreach (var step in content.Steps) html.Append("<li style='margin-bottom:4px'>").Append(Encode(step)).Append("</li>");
        html.Append("</ul>")
            .Append("<p style='margin-top:18px'><a style='color:").Append(EmailBrand.Color(item.Jurisdiction)).Append(";font-weight:600' href='").Append(Encode(link)).Append("'>")
            .Append(Encode(readMore)).Append("</a></p>")
            .Append("<p style='color:#55646c;font-size:12px'>").Append(Encode(disclaimer)).Append("</p>")
            .Append("<p style='color:#55646c;font-size:12px;border-top:1px solid #e2e8e6;padding-top:10px'>")
            .Append(Encode(why)).Append(" <a style='color:#55646c' href='").Append(Encode(unsubscribe)).Append("'>").Append(Encode(stop)).Append("</a><br>")
            .Append(Encode(sender)).Append("</p>")
            .Append("</div>");

        return new IssueText(content.Title, html.ToString(), text.ToString(), unsubscribe);
    }

    /// <summary>"Complice · 123 Main St, Toronto ON · https://compliceontario.ca/en/news".</summary>
    private static string Sender(NewsletterOptions options, string siteUrl) =>
        string.Join(" · ", new[] { options.SenderName, options.MailingAddress, siteUrl }.Where(p => !string.IsNullOrWhiteSpace(p)));

    /// <summary>The province's own text (roadmap #65: Québec items name Québec), else the plain one.</summary>
    internal static string InProvince(IStringLocalizer<SharedResource> t, string name, string jurisdiction)
    {
        if (ProvinceLocalizer.KeyFor(name, jurisdiction) is { } key && t[key] is { ResourceNotFound: false } own) return own.Value;
        return t[name].Value;
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    /// <summary>Renders texts and dates in one language, then puts the previous culture back.</summary>
    private readonly struct LanguageScope : IDisposable
    {
        private readonly CultureInfo culture, uiCulture;

        public LanguageScope(string language)
        {
            (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        }

        public void Dispose() => (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
    }
}
