using System.Globalization;
using System.Net;
using System.Text;
using Complice.Core.Email;
using Complice.Core.Employees;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Signing;

/// <summary>
/// Roadmap 103 (NH-08): "{Name} has finished their new-hire pack", to the business's owners, once, when the new hire has
/// done every step (their rights and every policy to sign). It names the person and leads to their page; it holds no
/// link that signs. Owners whose weekly reminder is off do not get it (the same switch as the policy update emails).
/// </summary>
public static class NewHireDoneEmail
{
    /// <summary>After a signature or the first open of their rights on the signing page: when the person is a new hire and
    /// the pack is now complete, records it and queues the owners' email (the database decides, once).</summary>
    public static async Task NotifyAsync(HttpContext http, NewHireData newHires, OutboxSignal outbox, IStringLocalizer<SharedResource> t,
        SigningBundle link, CancellationToken cancellationToken)
    {
        if (!link.ShowsRights(OntarioClock.Today)) return;
        var notes = Build(t, link.JurisdictionCode, link.LegalName, link.FullName, link.EmployeeId, SiteLinks.Origin(http, link.JurisdictionCode));
        if (await newHires.PackFinishedAsync(link.TenantId, link.EmployeeId, notes, cancellationToken)) outbox.Notify();
    }

    /// <summary>The email in English and in French; each owner gets the one in their language.</summary>
    public static IReadOnlyList<OwnerNote> Build(
        IStringLocalizer<SharedResource> t, string jurisdictionCode, string businessName, string employeeName, int employeeId, string origin) =>
        Cultures.Supported.Select(language => Build(t, language, jurisdictionCode, businessName, employeeName, employeeId, origin)).ToList();

    public static OwnerNote Build(
        IStringLocalizer<SharedResource> t, string language, string jurisdictionCode, string businessName, string employeeName, int employeeId, string origin)
    {
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try
        {
            var page = $"{origin.TrimEnd('/')}/{language}/app/employee/{employeeId}";
            var subject = t["PackDoneEmailSubject", employeeName].Value;
            var body = t["PackDoneEmailBody", employeeName].Value;
            var button = t["PackDoneEmailButton"].Value;
            var why = t["PackDoneEmailWhy"].Value;
            var footer = t["SignEmailFooter", businessName].Value;

            var text = new StringBuilder().Append(body).Append("\n\n")
                .Append(button).Append(Cultures.Colon(language)).Append(page).Append("\n\n").Append(why).Append('\n').Append(footer).Append('\n');
            var html = new StringBuilder()
                .Append("<div style='font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:520px'>")
                .Append("<p>").Append(Encode(body)).Append("</p>")
                .Append("<p><a href='").Append(Encode(page)).Append("' style='").Append(EmailBrand.ButtonStyle(jurisdictionCode)).Append("'>")
                .Append(Encode(button)).Append("</a></p>")
                .Append("<p style='color:#5d6b75;font-size:13px'>").Append(Encode(why)).Append("<br>").Append(Encode(footer)).Append("</p></div>");
            return new OwnerNote(language, subject, html.ToString(), text.ToString());
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
