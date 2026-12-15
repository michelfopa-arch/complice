using System.Globalization;
using System.Net;
using System.Text;
using Complice.Core.Employees;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Signing;

/// <summary>
/// The short note to the business's owners when someone without an email address on file asks for a new signing link
/// from an expired one (roadmap #87, slice G). It names the person and leads to "Signatures by person", where the owner
/// shows a link or QR code, or prints a sheet. It holds no link that signs.
/// </summary>
public static class RenewOwnerNote
{
    /// <summary>The note in English and in French; each owner gets the one in their language.</summary>
    public static IReadOnlyList<OwnerNote> Build(
        IStringLocalizer<SharedResource> t, string jurisdictionCode, string businessName, string employeeName, string origin) =>
        Cultures.Supported.Select(language => Build(t, language, jurisdictionCode, businessName, employeeName, origin)).ToList();

    public static OwnerNote Build(
        IStringLocalizer<SharedResource> t, string language, string jurisdictionCode, string businessName, string employeeName, string origin)
    {
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try
        {
            var page = $"{origin.TrimEnd('/')}/{language}/app/signatures";
            var subject = t["RenewNoteSubject", employeeName].Value;
            var body = t["RenewNoteBody", employeeName].Value;
            var button = t["RenewNoteButton"].Value;
            var footer = t["SignEmailFooter", businessName].Value;

            var text = new StringBuilder().Append(body).Append("\n\n")
                .Append(button).Append(Cultures.Colon(language)).Append(page).Append("\n\n").Append(footer).Append('\n');
            var html = new StringBuilder()
                .Append("<div style='font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:520px'>")
                .Append("<p>").Append(Encode(body)).Append("</p>")
                .Append("<p><a href='").Append(Encode(page)).Append("' style='").Append(Complice.Core.Email.EmailBrand.ButtonStyle(jurisdictionCode)).Append("'>")
                .Append(Encode(button)).Append("</a></p>")
                .Append("<p style='color:#5d6b75;font-size:13px'>").Append(Encode(footer)).Append("</p></div>");
            return new OwnerNote(language, subject, html.ToString(), text.ToString());
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
