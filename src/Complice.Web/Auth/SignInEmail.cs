using System.Net;
using Complice.Core.Email;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Auth;

/// <summary>Builds the sign-in email in the current request's language.</summary>
public static class SignInEmail
{
    public static EmailMessage Build(IStringLocalizer<SharedResource> t, string to, string code, string link, string jurisdictionCode)
    {
        var subject = t["EmailSubject", code].Value;
        var intro = t["EmailIntro"].Value;
        var expires = t["EmailExpires"].Value;
        var orLink = t["EmailOrLink"].Value;
        var ignore = t["EmailIgnore"].Value;

        var text = $"{intro}\n\n{code}\n\n{expires}\n\n{orLink}\n{link}\n\n{ignore}\n";

        var html = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:520px">
              <p>{WebUtility.HtmlEncode(intro)}</p>
              <p style="font-size:32px;font-weight:700;letter-spacing:6px;color:{EmailBrand.Color(jurisdictionCode)}">{code}</p>
              <p>{WebUtility.HtmlEncode(expires)}</p>
              <p>{WebUtility.HtmlEncode(orLink)}<br><a href="{WebUtility.HtmlEncode(link)}">{WebUtility.HtmlEncode(link)}</a></p>
              <p style="color:#5d6b75;font-size:13px">{WebUtility.HtmlEncode(ignore)}</p>
            </div>
            """;

        return new EmailMessage(to, subject, html, text);
    }
}
