using System.Globalization;
using System.Net;
using Complice.Core.Email;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Auth;

/// <summary>The email inviting a manager, owner or accountant to a business, in the language the owner chose for them.</summary>
public static class InvitationEmail
{
    /// <summary>Legal review 2026-12-17 (m-10): who hands a business over, as the owner's email names them: "Practice
    /// (email)", or the email alone when no practice name is known.</summary>
    public static string OwnerInviter(string? practiceName, string email) =>
        string.IsNullOrWhiteSpace(practiceName) ? email : $"{practiceName.Trim()} ({email})";

    public static EmailMessage Build(
        IStringLocalizer<SharedResource> t, string language, string to, string businessName, string inviter, string link,
        string jurisdictionCode, string kind = Complice.Core.Auth.InvitationKinds.Manager)
    {
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try
        {
            var subject = t["InviteEmailSubject", businessName].Value;
            // Roadmap #24: an accountant hands a business to its owner, or a business invites its accountant.
            var intro = t[kind switch
            {
                Complice.Core.Auth.InvitationKinds.Owner => "InviteEmailIntroOwner",
                Complice.Core.Auth.InvitationKinds.Accountant => "InviteEmailIntroAccountant",
                _ => "InviteEmailIntro",
            }, inviter, businessName].Value;
            var button = t["InviteEmailButton"].Value;
            var expires = t["InviteEmailExpires"].Value;
            var ignore = t["InviteEmailIgnore"].Value;

            var text = $"{intro}\n\n{button}{Cultures.Colon(language)}{link}\n\n{expires}\n\n{ignore}\n";
            var html = $"""
                <div style="font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:520px">
                  <p>{WebUtility.HtmlEncode(intro)}</p>
                  <p><a href="{WebUtility.HtmlEncode(link)}" style="{EmailBrand.ButtonStyle(jurisdictionCode)}">{WebUtility.HtmlEncode(button)}</a></p>
                  <p style="font-size:13px">{WebUtility.HtmlEncode(link)}</p>
                  <p style="color:#5d6b75;font-size:13px">{WebUtility.HtmlEncode(expires)}<br>{WebUtility.HtmlEncode(ignore)}</p>
                </div>
                """;
            return new EmailMessage(to, subject, html, text);
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }
}
