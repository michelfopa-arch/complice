namespace Complice.Core.Email;

/// <param name="ListUnsubscribeUrl">Newsletter emails only: sent as the List-Unsubscribe and List-Unsubscribe-Post headers (RFC 8058).</param>
/// <param name="From">The sender for this email; null uses Email:FromAddress. The outbox worker sets it from the email's province.</param>
public sealed record EmailMessage(string To, string Subject, string HtmlBody, string TextBody, string? ListUnsubscribeUrl = null, string? From = null);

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

    /// <summary>File provider: folder for .eml files. Environment variables are expanded.</summary>
    public string FileFolder { get; set; } = @"%LOCALAPPDATA%\Complice\mail";

    /// <summary>Azure Communication Services endpoint, for example https://complice-mail.canada.communication.azure.com. Access uses managed identity.</summary>
    public string? AcsEndpoint { get; set; }
}
