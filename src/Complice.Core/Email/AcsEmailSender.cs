using Azure;
using Azure.Communication.Email;
using Azure.Identity;

namespace Complice.Core.Email;

/// <summary>
/// Sends email through Azure Communication Services, signed in with managed identity. ACS takes only a sender address per
/// message: the display name is the one set on that sender address (its MailFrom sender username, "Complice", set by
/// scripts/azure-domain.ps1), so
/// <see cref="EmailMessage.FromName"/> ("{Business} via Complice", NH-07) cannot be set per email here; the emails to
/// staff name the business in the subject and the first line instead. No Reply-To is set.
/// </summary>
public sealed class AcsEmailSender(Uri endpoint, string from) : IEmailSender
{
    private readonly EmailClient _client = new(endpoint, new DefaultAzureCredential());

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var content = new EmailContent(message.Subject) { Html = message.HtmlBody, PlainText = message.TextBody };
        var email = new Azure.Communication.Email.EmailMessage(message.From ?? from, message.To, content);
        if (message.ListUnsubscribeUrl is not null)
        {
            email.Headers.Add("List-Unsubscribe", $"<{message.ListUnsubscribeUrl}>");
            email.Headers.Add("List-Unsubscribe-Post", "List-Unsubscribe=One-Click");
        }
        if (message.Attachment is { } file)
            email.Attachments.Add(new Azure.Communication.Email.EmailAttachment(file.Name, file.ContentType, BinaryData.FromBytes(file.Content)));
        await _client.SendAsync(WaitUntil.Started, email, cancellationToken);
    }
}
