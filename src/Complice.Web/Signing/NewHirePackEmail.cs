using System.Globalization;
using System.Net;
using System.Text;
using Complice.Core.Employees;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Signing;

/// <summary>
/// The welcome email of the new-hire pack, in the employee's language: the employment standards poster (Ontario) or
/// the CNESST page on workers' rights (Québec, optional information), and the policies to sign. The texts follow the
/// business's province, not the address the owner is on, so the Québec text has its own key rather than a "__QC" one.
/// The policies are listed with one button to the employee's per-person signing link (roadmap #87). NH-07: it names
/// the business, the first day when known, and says to contact the business (replies to the email are not read).
/// </summary>
public static class NewHirePackEmail
{
    /// <summary>
    /// The current "Employment Standards in Ontario" poster, the PDF itself (NH-04: a link to the document, not to the
    /// list of posters). ontario.ca refuses automated reading (HTTP 403 to the developer's fetch, 2026-12-15); these
    /// addresses come from the legal checker's reading of ontario.ca "Posters required in the workplace" on 2026-12-15
    /// ("Version 9.0", files dated 2023-08-28) and are watched by the law watch
    /// (docs/law-watch/sources.json, on-ontario-2024-11-mlitsd-employment-standards-poster-en-2023-08-28-pdf).
    /// When Ontario publishes a new version, change both here.
    /// </summary>
    public const string EsaPosterPdfEn = "https://www.ontario.ca/files/2024-11/mlitsd-employment-standards-poster-en-2023-08-28.pdf";
    public const string EsaPosterPdfFr = "https://www.ontario.ca/files/2024-11/mlitsd-employment-standards-poster-fr-2023-08-28.pdf";

    /// <summary>The ontario.ca page that lists the posters and the ways to provide the ESA poster (the source to cite).</summary>
    public const string EsaPosterSourceUrl = "https://www.ontario.ca/page/posters-required-workplace";

    /// <summary>The CNESST page on workers' rights and obligations (French only: the English address sends there).</summary>
    public const string QuebecRightsUrl = "https://www.cnesst.gouv.qc.ca/fr/droits-obligations-travailleuses-travailleurs";

    /// <summary>
    /// The poster PDFs a person gets, in order: English always; for a French reader the French one too. The ministry's
    /// guide has a translation given "in addition to" the English copy (ESA s. 2(6), as the Policy Manual quotes it).
    /// </summary>
    public static IReadOnlyList<(string Language, string Url)> EsaPosters(string language) =>
        language == "fr" ? [("en", EsaPosterPdfEn), ("fr", EsaPosterPdfFr)] : [("en", EsaPosterPdfEn)];

    public static (string Subject, string Html, string Text) Build(
        IStringLocalizer<SharedResource> t, string language, string jurisdictionCode, string businessName, string employeeName,
        IReadOnlyList<string> policies, string? link, DateOnly? firstDay = null)
    {
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        var brand = Complice.Core.Email.EmailBrand.Color(jurisdictionCode);
        var quebec = jurisdictionCode == "QC";
        try
        {
            var subject = t["PackEmailSubject", businessName].Value;
            var hello = t["PackEmailHello", employeeName].Value;
            var intro = t[quebec ? "PackEmailIntroQuebec" : "PackEmailIntro", businessName].Value;
            var start = firstDay is { } day ? t["PackEmailFirstDay", day.ToLongText()].Value : null;
            var posterTitle = t["PackEmailPosterTitle"].Value;
            var posterText = t[quebec ? "PackEmailRightsTextQuebec" : "PackEmailPosterText"].Value;
            IReadOnlyList<(string Label, string Url)> rights = quebec
                ? [(QuebecRightsUrl, QuebecRightsUrl)]
                : EsaPosters(language).Select(p => (t["PackEmailPosterPdf_" + p.Language].Value, p.Url)).ToList();
            var policiesTitle = t["PackEmailPoliciesTitle"].Value;
            var button = t["SignEmailButton"].Value;
            var expires = t["SignEmailExpires"].Value;
            var contact = t["PackEmailContact", businessName].Value;

            var text = new StringBuilder().Append(hello).Append("\n\n").Append(intro).Append('\n');
            if (start is not null) text.Append(start).Append('\n');
            text.Append('\n').Append(posterTitle).Append('\n').Append(posterText).Append('\n');
            foreach (var (label, url) in rights)
                text.Append(label == url ? "" : label + Cultures.Colon(language)).Append(url).Append('\n');
            text.Append('\n');

            var html = new StringBuilder()
                .Append("<div style='font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:560px'>")
                .Append("<p>").Append(Encode(hello)).Append("</p><p>").Append(Encode(intro));
            if (start is not null) html.Append("<br><strong>").Append(Encode(start)).Append("</strong>");
            html.Append("</p>")
                .Append("<h3 style='font-size:15px;margin:18px 0 6px'>1. ").Append(Encode(posterTitle)).Append("</h3>")
                .Append("<p>").Append(Encode(posterText));
            foreach (var (label, url) in rights)
                html.Append("<br><a style='color:").Append(brand).Append("' href='").Append(Encode(url)).Append("'>").Append(Encode(label)).Append("</a>");
            html.Append("</p>");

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
            text.Append(contact).Append('\n');
            html.Append("<p style='color:#5d6b75;font-size:13px'>").Append(Encode(contact)).Append("</p></div>");
            return (subject, html.ToString(), text.ToString());
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
