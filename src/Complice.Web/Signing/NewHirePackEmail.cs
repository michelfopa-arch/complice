using System.Globalization;
using System.Net;
using System.Text;
using Complice.Core.Employees;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Signing;

/// <summary>The welcome email of the new-hire pack, in the employee's language: the employment standards poster and the policies to sign.</summary>
public static class NewHirePackEmail
{
    /// <summary>Where Ontario publishes the latest employment standards poster (the short address the ministry gives).</summary>
    public const string EsaPosterUrl = "https://www.ontario.ca/ESAposter";

    public static (string Subject, string Html, string Text) Build(
        IStringLocalizer<SharedResource> t, string language, string businessName, string employeeName,
        IReadOnlyList<(string Title, string Link)> policies)
    {
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try
        {
            var subject = t["PackEmailSubject", businessName].Value;
            var hello = t["PackEmailHello", employeeName].Value;
            var intro = t["PackEmailIntro", businessName].Value;
            var posterTitle = t["PackEmailPosterTitle"].Value;
            var posterText = t["PackEmailPosterText"].Value;
            var policiesTitle = t["PackEmailPoliciesTitle"].Value;
            var expires = t["PackEmailExpires"].Value;
            var footer = t["SignEmailFooter", businessName].Value;

            var text = new StringBuilder()
                .Append(hello).Append("\n\n").Append(intro).Append("\n\n")
                .Append(posterTitle).Append('\n').Append(posterText).Append('\n').Append(EsaPosterUrl).Append("\n\n");
            var html = new StringBuilder()
                .Append("<div style='font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:560px'>")
                .Append("<p>").Append(Encode(hello)).Append("</p><p>").Append(Encode(intro)).Append("</p>")
                .Append("<h3 style='font-size:15px;margin:18px 0 6px'>1. ").Append(Encode(posterTitle)).Append("</h3>")
                .Append("<p>").Append(Encode(posterText)).Append("<br><a style='color:#0f6e6a' href='").Append(Encode(EsaPosterUrl)).Append("'>")
                .Append(Encode(EsaPosterUrl)).Append("</a></p>");

            if (policies.Count > 0)
            {
                text.Append(policiesTitle).Append('\n');
                html.Append("<h3 style='font-size:15px;margin:18px 0 6px'>2. ").Append(Encode(policiesTitle)).Append("</h3><ul style='padding-left:18px;margin:0'>");
                foreach (var (title, link) in policies)
                {
                    text.Append("- ").Append(title).Append("\n  ").Append(link).Append('\n');
                    html.Append("<li style='margin-bottom:6px'><a style='color:#0f6e6a' href='").Append(Encode(link)).Append("'>").Append(Encode(title)).Append("</a></li>");
                }
                text.Append('\n').Append(expires).Append("\n\n");
                html.Append("</ul><p style='color:#5d6b75;font-size:13px'>").Append(Encode(expires)).Append("</p>");
            }
            text.Append(footer).Append('\n');
            html.Append("<p style='color:#5d6b75;font-size:13px'>").Append(Encode(footer)).Append("</p></div>");
            return (subject, html.ToString(), text.ToString());
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
