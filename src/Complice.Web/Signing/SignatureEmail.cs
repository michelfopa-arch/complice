using System.Globalization;
using System.Net;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Signing;

/// <summary>Builds the "read and sign" email in the employee's language, not the owner's.</summary>
public static class SignatureEmail
{
    public static (string Subject, string Html, string Text) Build(
        IStringLocalizer<SharedResource> t, string language, string businessName, string policyTitle, string link)
    {
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try
        {
            var subject = t["SignEmailSubject", policyTitle].Value;
            var intro = t["SignEmailIntro", businessName, policyTitle].Value;
            var button = t["SignEmailButton"].Value;
            var expires = t["SignEmailExpires"].Value;
            var footer = t["SignEmailFooter", businessName].Value;

            var text = $"{intro}\n\n{button}{Cultures.Colon(language)}{link}\n\n{expires}\n\n{footer}\n";
            var html = $"""
                <div style="font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:520px">
                  <p>{WebUtility.HtmlEncode(intro)}</p>
                  <p><a href="{WebUtility.HtmlEncode(link)}" style="display:inline-block;background:#0f6e6a;color:#fff;padding:10px 18px;border-radius:6px;text-decoration:none">{WebUtility.HtmlEncode(button)}</a></p>
                  <p style="font-size:13px">{WebUtility.HtmlEncode(link)}</p>
                  <p style="color:#5d6b75;font-size:13px">{WebUtility.HtmlEncode(expires)}<br>{WebUtility.HtmlEncode(footer)}</p>
                </div>
                """;
            return (subject, html, text);
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }
}
