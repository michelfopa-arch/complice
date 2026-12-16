namespace Complice.Core.Email;

/// <param name="ListUnsubscribeUrl">Newsletter emails only: sent as the List-Unsubscribe and List-Unsubscribe-Post headers (RFC 8058).</param>
/// <param name="From">The sender for this email; null uses Email:FromAddress. The outbox worker sets it from the email's province.</param>
/// <param name="FromName">The sender's display name (NH-07): "{Business} via Complice" for an email to a business's staff;
/// null shows the address alone. No Reply-To is set: replies never go to the owner's address.</param>
/// <param name="Attachment">Roadmap #102: one file to attach (a signed contract to keep), or null.</param>
public sealed record EmailMessage(string To, string Subject, string HtmlBody, string TextBody, string? ListUnsubscribeUrl = null, string? From = null,
    string? FromName = null, EmailAttachment? Attachment = null)
{
    /// <summary>
    /// The largest file Complice attaches. Azure Communication Services accepts at most 10 MB for a whole message,
    /// attachments included, and an attachment is sent in base64 (a third larger): 7 MB of file stays under that with
    /// room for the text. A larger file gets a download link instead.
    /// </summary>
    public const long MaxAttachmentBytes = 7 * 1024 * 1024;

    /// <summary>
    /// The display name for an email sent for a business (NH-07): "{business} via Complice", on one line, without the
    /// characters that would break a header (quotes, angle brackets, line breaks). Null when there is no business.
    /// </summary>
    public static string? SenderName(string? businessName)
    {
        if (string.IsNullOrWhiteSpace(businessName)) return null;
        var clean = new string(businessName.Where(c => !char.IsControl(c) && c is not ('"' or '<' or '>' or '\\')).ToArray());
        clean = string.Join(' ', clean.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (clean.Length > 100) clean = clean[..100].TrimEnd();
        return clean.Length == 0 ? null : $"{clean} via Complice";
    }
}

/// <summary>A file attached to an email (roadmap #102).</summary>
public sealed record EmailAttachment(string Name, string ContentType, byte[] Content);

/// <summary>Sends email through the configured provider (AD-8). Only the background outbox sender calls it (AD-9).</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>"File" (laptops, default), "Smtp" (laptops, real emails through Gmail) or "AzureCommunicationServices" (Azure).</summary>
    public string Provider { get; set; } = "File";

    /// <summary>Smtp provider settings. Username and password go in user secrets, never in git.</summary>
    public SmtpOptions Smtp { get; set; } = new();

    /// <summary>The sender when no province address is set, and for operator emails (error alerts).</summary>
    public string FromAddress { get; set; } = "no-reply@complice.local";

    /// <summary>Sender per province, for example "QC" → "noreply@complicequebec.ca": each province has its own domain (AD-34).</summary>
    public Dictionary<string, string> FromAddresses { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The sender for an email of this province, or <see cref="FromAddress"/>.</summary>
    public string FromFor(string? jurisdictionCode) =>
        jurisdictionCode is not null && FromAddresses.TryGetValue(jurisdictionCode, out var address) && !string.IsNullOrWhiteSpace(address) ? address : FromAddress;

    /// <summary>NH-07: the sender name on emails to owners and everyone else: "Complice", never a province's name. The
    /// address stays the province's (<see cref="FromAddresses"/>).</summary>
    public string DisplayName { get; set; } = "Complice";

    /// <summary>The sender name of one email: "{Business} via Complice" for an email to a business's staff
    /// (<paramref name="businessName"/>), else <see cref="DisplayName"/>.</summary>
    public string SenderNameFor(string? businessName) => EmailMessage.SenderName(businessName) ?? DisplayName;

    /// <summary>File provider: folder for .eml files. Environment variables are expanded.</summary>
    public string FileFolder { get; set; } = @"%LOCALAPPDATA%\Complice\mail";

    /// <summary>Azure Communication Services endpoint, for example https://complice-mail.canada.communication.azure.com. Access uses managed identity.</summary>
    public string? AcsEndpoint { get; set; }
}
