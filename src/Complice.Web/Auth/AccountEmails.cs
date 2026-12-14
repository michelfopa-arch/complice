using System.Globalization;
using System.Net;
using Complice.Core.Email;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Auth;

/// <summary>The emails of the account page (roadmap #13), in the user's language.</summary>
public static class AccountEmails
{
    /// <summary>To the new address: the link that confirms the change.</summary>
    public static EmailMessage ConfirmChange(IStringLocalizer<SharedResource> t, string language, string to, string link, string jurisdictionCode) =>
        InCulture(language, () =>
        {
            var intro = t["EmailChangeIntro"].Value;
            var button = t["EmailChangeButton"].Value;
            var expires = t["EmailChangeExpires"].Value;
            var ignore = t["EmailChangeIgnore"].Value;
            var text = $"{intro}\n\n{button}{Cultures.Colon(language)}{link}\n\n{expires}\n\n{ignore}\n";
            var html = $"""
                <div style="font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:520px">
                  <p>{WebUtility.HtmlEncode(intro)}</p>
                  <p><a href="{WebUtility.HtmlEncode(link)}" style="{EmailBrand.ButtonStyle(jurisdictionCode)}">{WebUtility.HtmlEncode(button)}</a></p>
                  <p style="font-size:13px">{WebUtility.HtmlEncode(link)}</p>
                  <p style="color:#5d6b75;font-size:13px">{WebUtility.HtmlEncode(expires)}<br>{WebUtility.HtmlEncode(ignore)}</p>
                </div>
                """;
            return new EmailMessage(to, t["EmailChangeSubject"].Value, html, text);
        });

    /// <summary>To the old address, once the change is done: so a change nobody asked for does not go unnoticed.</summary>
    public static EmailMessage ChangedNotice(IStringLocalizer<SharedResource> t, string language, string to, string newEmail) =>
        InCulture(language, () =>
        {
            var body = t["EmailChangedBody", newEmail].Value;
            var warning = t["EmailChangedWarning"].Value;
            var text = $"{body}\n\n{warning}\n";
            var html = $"""
                <div style="font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:520px">
                  <p>{WebUtility.HtmlEncode(body)}</p>
                  <p style="color:#5d6b75;font-size:13px">{WebUtility.HtmlEncode(warning)}</p>
                </div>
                """;
            return new EmailMessage(to, t["EmailChangedSubject"].Value, html, text);
        });

    /// <summary>
    /// To the owner who closed the business (Director decision 2026-12-14): when the records are deleted, and the link
    /// that downloads the copy saved at closing until then. The outbox clears its body once sent (the link is a secret).
    /// </summary>
    public static EmailMessage Closing(
        IStringLocalizer<SharedResource> t, string language, string to, string businessName, DateTime purgeAfterUtc, int keepDays,
        string link, string jurisdictionCode) =>
        InCulture(language, () =>
        {
            var deletedOn = OntarioClock.FromUtc(purgeAfterUtc).ToLongText();
            var intro = t["ClosingEmailIntro", businessName].Value;
            var delete = t["ClosingEmailDelete", deletedOn, keepDays].Value;
            var download = t["ClosingEmailDownload"].Value;
            var button = t["ClosingEmailButton"].Value;
            var keep = t["ClosingEmailKeep"].Value;
            var footer = t["ClosingEmailFooter", businessName].Value;
            var text = $"{intro}\n\n{delete}\n\n{download}\n{button}{Cultures.Colon(language)}{link}\n\n{keep}\n\n{footer}\n";
            var html = $"""
                <div style="font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:520px">
                  <p>{WebUtility.HtmlEncode(intro)}</p>
                  <p><strong>{WebUtility.HtmlEncode(delete)}</strong></p>
                  <p>{WebUtility.HtmlEncode(download)}</p>
                  <p><a href="{WebUtility.HtmlEncode(link)}" style="{EmailBrand.ButtonStyle(jurisdictionCode)}">{WebUtility.HtmlEncode(button)}</a></p>
                  <p style="font-size:13px">{WebUtility.HtmlEncode(link)}</p>
                  <p style="color:#5d6b75;font-size:13px">{WebUtility.HtmlEncode(keep)}<br>{WebUtility.HtmlEncode(footer)}</p>
                </div>
                """;
            return new EmailMessage(to, t["ClosingEmailSubject", businessName, deletedOn].Value, html, text);
        });

    private static EmailMessage InCulture(string language, Func<EmailMessage> build)
    {
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try
        {
            return build();
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }
}
