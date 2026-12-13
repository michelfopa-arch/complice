using Azure;
using Azure.Communication.Email;
using Azure.Identity;

namespace Complice.Core.Email;

/// <summary>Sends email through Azure Communication Services, signed in with managed identity.</summary>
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
        await _client.SendAsync(WaitUntil.Started, email, cancellationToken);
    }
}
