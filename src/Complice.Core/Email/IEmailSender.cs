namespace Complice.Core.Email;

public sealed record EmailMessage(string To, string Subject, string HtmlBody, string TextBody);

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

    public string FromAddress { get; set; } = "no-reply@complice.local";

    /// <summary>File provider: folder for .eml files. Environment variables are expanded.</summary>
    public string FileFolder { get; set; } = @"%LOCALAPPDATA%\Complice\mail";

    /// <summary>Azure Communication Services endpoint, for example https://complice-mail.canada.communication.azure.com. Access uses managed identity.</summary>
    public string? AcsEndpoint { get; set; }
}
