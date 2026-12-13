using System.Text;
using Microsoft.Extensions.Logging;

namespace Complice.Core.Email;

/// <summary>Writes each email as an .eml file instead of sending it. Open the file with Outlook or any mail app.</summary>
public sealed class FileEmailSender : IEmailSender
{
    private readonly string _folder;
    private readonly string _from;
    private readonly ILogger<FileEmailSender> _logger;

    public FileEmailSender(string folder, string from, ILogger<FileEmailSender> logger)
    {
        _folder = Path.GetFullPath(Environment.ExpandEnvironmentVariables(folder));
        _from = from;
        _logger = logger;
        Directory.CreateDirectory(_folder);
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var boundary = "complice-" + Guid.NewGuid().ToString("N");
        var eml = new StringBuilder()
            .AppendLine($"From: {message.From ?? _from}")
            .AppendLine($"To: {message.To}")
            .AppendLine($"Subject: =?utf-8?B?{Convert.ToBase64String(Encoding.UTF8.GetBytes(message.Subject))}?=")
            .AppendLine($"Date: {DateTimeOffset.UtcNow:R}")
            .Append(message.ListUnsubscribeUrl is null ? "" : $"List-Unsubscribe: <{message.ListUnsubscribeUrl}>\r\nList-Unsubscribe-Post: List-Unsubscribe=One-Click\r\n")
            .AppendLine("MIME-Version: 1.0")
            .AppendLine($"Content-Type: multipart/alternative; boundary=\"{boundary}\"")
            .AppendLine()
            .AppendLine($"--{boundary}")
            .AppendLine("Content-Type: text/plain; charset=utf-8")
            .AppendLine()
            .AppendLine(message.TextBody)
            .AppendLine($"--{boundary}")
            .AppendLine("Content-Type: text/html; charset=utf-8")
            .AppendLine()
            .AppendLine(message.HtmlBody)
            .AppendLine($"--{boundary}--")
            .ToString();

        var path = Path.Combine(_folder, $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.eml");
        await File.WriteAllTextAsync(path, eml, new UTF8Encoding(false), cancellationToken);
        _logger.LogInformation("Email written to {Path} (subject: {Subject})", path, message.Subject);
    }
}
