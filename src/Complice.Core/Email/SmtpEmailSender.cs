using System.Net;
using System.Net.Mail;
using System.Net.Mime;

namespace Complice.Core.Email;

/// <summary>
/// Development only: sends real emails through an SMTP server, for example Gmail with an app password,
/// to receive sign-in codes in a real inbox. Production uses Azure Communication Services.
/// </summary>
public sealed class SmtpEmailSender(SmtpOptions options, string from) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        // NH-07: the display name ("{Business} via Complice"); MailAddress encodes it.
        var sender = new MailAddress(message.From ?? from, message.FromName, System.Text.Encoding.UTF8);
        using var mail = new MailMessage(sender, new MailAddress(message.To)) { Subject = message.Subject, Body = message.TextBody };
        mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(message.HtmlBody, null, MediaTypeNames.Text.Html));
        if (message.Attachment is { } file)
            mail.Attachments.Add(new Attachment(new MemoryStream(file.Content), file.Name, file.ContentType));
        if (message.ListUnsubscribeUrl is not null)
        {
            mail.Headers.Add("List-Unsubscribe", $"<{message.ListUnsubscribeUrl}>");
            mail.Headers.Add("List-Unsubscribe-Post", "List-Unsubscribe=One-Click");
        }

        using var client = new SmtpClient(options.Host, options.Port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(options.Username, options.Password),
        };
        await client.SendMailAsync(mail, cancellationToken);
    }
}

public sealed class SmtpOptions
{
    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public string? Username { get; set; }
    public string? Password { get; set; }
}
