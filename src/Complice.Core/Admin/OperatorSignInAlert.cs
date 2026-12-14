using System.Data;
using System.Globalization;
using System.Net;
using System.Text.Json;
using Complice.Core.Data;
using Complice.Core.Email;
using Dapper;

namespace Complice.Core.Admin;

/// <summary>
/// The email sent to every operator address each time an operator email signs in, whatever the method: a sign-in the
/// operator did not make is seen at once. In English: it is for the operator.
/// </summary>
public static class OperatorSignInAlert
{
    public static EmailMessage Build(string email, string method, DateTime whenUtc, string? ipAddress, string? userAgent, string? host)
    {
        var when = whenUtc.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
        string[] lines =
        [
            $"Account: {email}",
            $"Method: {Describe(method)}",
            $"Time: {when}",
            $"Address: {Cut(ipAddress, 64) ?? "unknown"}",
            $"Browser: {Cut(userAgent, 300) ?? "unknown"}",
            $"Site: {Cut(host, 200) ?? "unknown"}",
        ];
        const string intro = "An operator account just signed in to Complice. The admin page shows every business.";
        const string advice = "If this was not you: change the password of that mailbox and of the Microsoft account, then sign out "
            + "everywhere you can. To lock the admin page to Microsoft sign-in only, check Operator__SignInMethod on Azure.";
        var text = $"{intro}\n\n{string.Join("\n", lines)}\n\n{advice}\n";
        var html = "<div style=\"font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:620px\">"
            + $"<p>{WebUtility.HtmlEncode(intro)}</p><p>{string.Join("<br>", lines.Select(WebUtility.HtmlEncode))}</p>"
            + $"<p style=\"color:#5b6770;font-size:13px\">{WebUtility.HtmlEncode(advice)}</p></div>";
        return new EmailMessage("", $"[Complice] Operator sign-in ({Describe(method)}) at {when}", html, text);
    }

    private static string Describe(string method) => method switch
    {
        SignInMethods.Email => "emailed code or link",
        SignInMethods.Google => "Google",
        SignInMethods.Microsoft => "Microsoft",
        _ => method,
    };

    private static string? Cut(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var line = value.ReplaceLineEndings(" ").Trim();
        return line.Length <= max ? line : line[..max];
    }
}

/// <summary>Queues an email to every operator address.</summary>
public sealed class OperatorEmails(SqlConnectionFactory connections, OperatorOptions operators)
{
    /// <summary>How many emails were queued (one per distinct operator address).</summary>
    public async Task<int> QueueAsync(EmailMessage email, CancellationToken cancellationToken = default)
    {
        var to = operators.Emails.Select(e => e.Trim()).Where(e => e.Length > 0).ToArray();
        if (to.Length == 0) return 0;
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<int>(new CommandDefinition("ops.OperatorEmail_Queue", new
        {
            ToJson = JsonSerializer.Serialize(to),
            email.Subject,
            email.TextBody,
            email.HtmlBody,
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}
