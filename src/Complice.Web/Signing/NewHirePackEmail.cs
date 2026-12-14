using System.Globalization;
using System.Net;
using System.Text;
using Complice.Core.Employees;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Signing;

/// <summary>
/// The welcome email of the new-hire pack, in the employee's language: the employment standards poster (Ontario) or
/// the CNESST page on workers' rights (Québec), and the policies to sign. The texts follow the business's province,
/// not the address the owner is on, so the Québec text has its own key rather than a "__QC" one.
/// The policies are listed with one button to the employee's per-person signing link (roadmap #87).
/// </summary>
public static class NewHirePackEmail
{
    /// <summary>Where Ontario publishes the latest employment standards poster (the page its short address ontario.ca/ESAposter leads to).</summary>
    public const string EsaPosterUrl = "https://www.ontario.ca/page/posters-required-workplace";

    /// <summary>The CNESST page on workers' rights and obligations (French only: the English address sends there).</summary>
    public const string QuebecRightsUrl = "https://www.cnesst.gouv.qc.ca/fr/droits-obligations-travailleuses-travailleurs";

    public static string RightsUrl(string jurisdictionCode) => jurisdictionCode == "QC" ? QuebecRightsUrl : EsaPosterUrl;

    public static (string Subject, string Html, string Text) Build(
        IStringLocalizer<SharedResource> t, string language, string jurisdictionCode, string businessName, string employeeName,
        IReadOnlyList<string> policies, string? link)
    {
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        var posterUrl = RightsUrl(jurisdictionCode);
        var brand = Complice.Core.Email.EmailBrand.Color(jurisdictionCode);
        try
        {
            var subject = t["PackEmailSubject", businessName].Value;
            var hello = t["PackEmailHello", employeeName].Value;
            var intro = t[jurisdictionCode == "QC" ? "PackEmailIntroQuebec" : "PackEmailIntro", businessName].Value;
            var posterTitle = t["PackEmailPosterTitle"].Value;
            var posterText = t[jurisdictionCode == "QC" ? "PackEmailRightsTextQuebec" : "PackEmailPosterText"].Value;
            var policiesTitle = t["PackEmailPoliciesTitle"].Value;
            var button = t["SignEmailButton"].Value;
            var expires = t["SignEmailExpires"].Value;
            var footer = t["SignEmailFooter", businessName].Value;

            var text = new StringBuilder()
                .Append(hello).Append("\n\n").Append(intro).Append("\n\n")
                .Append(posterTitle).Append('\n').Append(posterText).Append('\n').Append(posterUrl).Append("\n\n");
            var html = new StringBuilder()
                .Append("<div style='font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:560px'>")
                .Append("<p>").Append(Encode(hello)).Append("</p><p>").Append(Encode(intro)).Append("</p>")
                .Append("<h3 style='font-size:15px;margin:18px 0 6px'>1. ").Append(Encode(posterTitle)).Append("</h3>")
                .Append("<p>").Append(Encode(posterText)).Append("<br><a style='color:").Append(brand).Append("' href='").Append(Encode(posterUrl)).Append("'>")
                .Append(Encode(posterUrl)).Append("</a></p>");

            if (policies.Count > 0 && link is not null)
            {
                text.Append(policiesTitle).Append('\n');
                html.Append("<h3 style='font-size:15px;margin:18px 0 6px'>2. ").Append(Encode(policiesTitle)).Append("</h3><ul style='padding-left:18px;margin:0 0 12px'>");
                foreach (var title in policies)
                {
                    text.Append("- ").Append(title).Append('\n');
                    html.Append("<li style='margin-bottom:4px'>").Append(Encode(title)).Append("</li>");
                }
                text.Append('\n').Append(button).Append(Cultures.Colon(language)).Append(link).Append("\n\n").Append(expires).Append("\n\n");
                html.Append("</ul><p><a href='").Append(Encode(link)).Append("' style='").Append(Complice.Core.Email.EmailBrand.ButtonStyle(jurisdictionCode)).Append("'>")
                    .Append(Encode(button)).Append("</a></p>")
                    .Append("<p style='font-size:13px'><a style='color:").Append(brand).Append("' href='").Append(Encode(link)).Append("'>").Append(Encode(link)).Append("</a></p>")
                    .Append("<p style='color:#5d6b75;font-size:13px'>").Append(Encode(expires)).Append("</p>");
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
