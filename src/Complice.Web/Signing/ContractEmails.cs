using System.Globalization;
using System.Net;
using System.Text;
using Complice.Core.Contracts;
using Complice.Core.Email;
using Complice.Core.Jurisdictions;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Signing;

/// <summary>
/// The emails about contracts (roadmap #102), in the reader's language, the same look as the "read and sign" email:
/// the link to sign one's copy (asked by the owner, or an automatic reminder), and the signed copy to keep, sent to the
/// two parties once every party signed. Never a word about the contract's content.
/// </summary>
public static class ContractEmails
{
    /// <summary>The address of a contract signing page: under /sign/ like the policy links, so the same protections
    /// apply (no caching, never indexed, the token masked in logs).</summary>
    public static string Link(string origin, string culture, string token) => $"{origin}/{culture}/sign/{token}/contract";

    public static (string Subject, string Html, string Text) Request(
        IStringLocalizer t, string language, string jurisdictionCode, string businessName, string personName, string title, int pages,
        string link, bool reminder) =>
        InLanguage(language, () =>
        {
            var subject = t[reminder ? "ContractEmailReminderSubject" : "ContractEmailSubject", businessName, title].Value;
            var lines = new[]
            {
                t["PackEmailHello", personName].Value,
                t[reminder ? "ContractEmailReminderIntro" : "ContractEmailIntro", businessName, title, pages].Value,
            };
            return Compose(subject, lines, t["ContractEmailButton"].Value, link, [t["SignEmailExpires"].Value, t["SignEmailFooter", businessName].Value],
                jurisdictionCode, language);
        });

    /// <summary>
    /// The signed copy for one party. <paramref name="attached"/>: the PDF is attached; otherwise <paramref name="link"/>
    /// downloads it and the email says why (too large to attach).
    /// </summary>
    public static (string Subject, string Html, string Text) Copy(
        IStringLocalizer t, string language, string jurisdictionCode, string businessName, string personName, string title, bool attached,
        string link) =>
        InLanguage(language, () =>
        {
            var subject = t["ContractCopyEmailSubject", title, businessName].Value;
            var lines = new List<string>
            {
                t["PackEmailHello", personName].Value,
                t["ContractCopyEmailIntro", title, businessName].Value,
                t["ContractCopyEmailKeep"].Value,
                attached ? t["ContractCopyEmailAttached"].Value : t["ContractCopyEmailTooLarge"].Value,
            };
            return Compose(subject, lines, t["ContractCopyEmailDownload"].Value, link,
                [t["ContractCopyEmailFooter"].Value], jurisdictionCode, language);
        });

    /// <summary>True when the copy can go as an attachment (<see cref="EmailMessage.MaxAttachmentBytes"/>).</summary>
    public static bool CanAttach(long bytes) => bytes <= EmailMessage.MaxAttachmentBytes;

    /// <summary>"contract-signed-lea-martin-20261216.pdf"-style name for the copy.</summary>
    public static string FileName(string title, string person, DateTime completedUtc)
    {
        static string Slug(string value)
        {
            var plain = new StringBuilder();
            foreach (var c in value.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                plain.Append(char.IsAsciiLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-');
            }
            var slug = string.Join('-', plain.ToString().Split('-', StringSplitOptions.RemoveEmptyEntries));
            return slug.Length == 0 ? "x" : slug[..Math.Min(slug.Length, 40)];
        }
        return $"{Slug(title)}-{Slug(person)}-{completedUtc:yyyyMMdd}.pdf";
    }

    private static (string, string, string) Compose(
        string subject, IReadOnlyList<string> lines, string button, string link, IReadOnlyList<string> small, string jurisdictionCode, string language)
    {
        var text = new StringBuilder();
        foreach (var line in lines) text.Append(line).Append("\n\n");
        text.Append(button).Append(Cultures.Colon(language)).Append(link).Append("\n\n");
        foreach (var line in small) text.Append(line).Append('\n');

        var brand = EmailBrand.Color(jurisdictionCode);
        var html = new StringBuilder().Append("<div style='font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:520px'>");
        foreach (var line in lines) html.Append("<p>").Append(Encode(line)).Append("</p>");
        html.Append("<p><a href='").Append(Encode(link)).Append("' style='").Append(EmailBrand.ButtonStyle(jurisdictionCode)).Append("'>")
            .Append(Encode(button)).Append("</a></p>")
            .Append("<p style='font-size:13px'><a style='color:").Append(brand).Append("' href='").Append(Encode(link)).Append("'>").Append(Encode(link)).Append("</a></p>")
            .Append("<p style='color:#5d6b75;font-size:13px'>").Append(string.Join("<br>", small.Select(Encode))).Append("</p></div>");
        return (subject, html.ToString(), text.ToString());
    }

    private static T InLanguage<T>(string language, Func<T> build)
    {
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try { return build(); }
        finally { (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture); }
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}

/// <summary>
/// What happens after a signature (roadmap #102): when the employer's countersignature completes a copy, the signed copy
/// is built and kept, and emailed to the two parties (attached, or a download link when too large). Also the
/// automatic reminders, with the rules of the policy reminders.
/// </summary>
public sealed class ContractCompletion(
    ContractData contracts, ContractFiles files, Core.Tenants.BusinessData business, JurisdictionOptions jurisdictions, OutboxSignal outbox,
    IStringLocalizer<SharedResource> t)
{
    /// <summary>Builds, keeps and emails the signed copy once every party signed. Returns true when it did now.</summary>
    public async Task<bool> CompleteAsync(int tenantId, int contractSignerId, int? actorUserId, string origin, CancellationToken cancellationToken = default)
    {
        var copy = await contracts.GetCopyAsync(tenantId, contractSignerId, cancellationToken);
        if (copy is not { Status: CopyStatus.Signed }) return false;
        var person = copy.SignatureOf(Party.Employee)!;
        var bytes = await files.CompleteAsync(tenantId, copy, SignatureProof.Words(t), person.Culture, actorUserId, cancellationToken);
        if (bytes is null) return false;

        var head = copy.Head;
        var employer = copy.SignatureOf(Party.Employer)!;
        var attach = ContractEmails.CanAttach(bytes.Length);
        // The person's own download link (Channel 'copy'), in the email whether the file is attached or not.
        var token = Core.Auth.LoginCodes.GenerateLinkToken();
        var personLink = ContractEmails.Link(origin, person.Culture, token);
        var ownerLink = $"{origin}/{employer.Culture}/app/contract/{head.ContractId}";
        var emails = new List<CopyEmail>();
        if (head.Email is not null)
        {
            var (subject, html, text) = ContractEmails.Copy(t, person.Culture, head.JurisdictionCode, head.LegalName, head.FullName, head.Title,
                attach, personLink);
            emails.Add(new CopyEmail(Party.Employee, subject, html, text, attach));
        }
        var (ownerSubject, ownerHtml, ownerText) = ContractEmails.Copy(t, employer.Culture, head.JurisdictionCode, head.LegalName,
            employer.UserName ?? employer.TypedName, $"{head.Title} · {head.FullName}", attach, ownerLink);
        emails.Add(new CopyEmail(Party.Employer, ownerSubject, ownerHtml, ownerText, attach));

        var name = ContractEmails.FileName(head.Title, head.FullName, DateTime.UtcNow);
        if (await contracts.EmailCopyAsync(tenantId, contractSignerId, emails, name, token, cancellationToken) > 0) outbox.Notify();
        return true;
    }

    /// <summary>Queues the contract reminders of one business that are due. Returns how many were queued.</summary>
    public async Task<int> RemindAsync(int tenantId, IReadOnlyList<DueContractReminder> due, CancellationToken cancellationToken = default)
    {
        var mine = due.Where(d => d.TenantId == tenantId).ToList();
        if (mine.Count == 0) return 0;
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is not { StaffRemindersEnabled: true }) return 0;
        var (jurisdictionCode, businessName) = (profile.JurisdictionCode, profile.LegalName);
        var copies = (await contracts.CopiesAsync(tenantId, cancellationToken: cancellationToken)).ToDictionary(c => c.ContractSignerId);
        var origin = SiteLinks.Origin(jurisdictions, jurisdictionCode);
        var reminders = new List<(DueContractReminder, ContractLinkRequest)>();
        foreach (var reminder in mine)
        {
            if (!copies.TryGetValue(reminder.ContractSignerId, out var copy) || copy.Email is null || copy.EmployeeSignedUtc is not null) continue;
            var token = Core.Auth.LoginCodes.GenerateLinkToken();
            var (subject, html, text) = ContractEmails.Request(t, copy.PreferredCulture, jurisdictionCode, businessName, copy.FullName, copy.Title,
                copy.PageCount, ContractEmails.Link(origin, copy.PreferredCulture, token), reminder: true);
            reminders.Add((reminder, new ContractLinkRequest(copy.ContractSignerId, token, subject, html, text)));
        }
        if (reminders.Count == 0) return 0;
        var queued = await contracts.SendRemindersAsync(tenantId, reminders, cancellationToken);
        if (queued > 0) outbox.Notify();
        return queued;
    }
}
