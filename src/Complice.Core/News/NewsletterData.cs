using System.Data;
using System.Security.Cryptography;
using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Email;
using Dapper;

namespace Complice.Core.News;

public enum SubscribeOutcome { Queued, AlreadyConfirmed, Throttled }

public enum ConfirmOutcome { Confirmed, AlreadyConfirmed, Expired, Invalid }

public sealed record NewsletterSubscriber(string Email, string JurisdictionCode, string Culture, bool IsSubscribed);

/// <summary>One language of a newsletter email, with <see cref="NewsletterData.TokenPlaceholder"/> where each person's unsubscribe token goes.</summary>
public sealed record IssueText(string Subject, string Html, string Text, string UnsubscribeUrl);

/// <summary>Calls the [news] newsletter procedures: double opt-in, unsubscribe, and sending a news item once.</summary>
public sealed class NewsletterData(SqlConnectionFactory connections)
{
    /// <summary>Where each subscriber's unsubscribe token goes in an issue's bodies and unsubscribe address.</summary>
    public const string TokenPlaceholder = "{{UNSUBSCRIBE_TOKEN}}";

    /// <summary>A random URL-safe token (256 bits), for confirmation links and unsubscribe links.</summary>
    public static string NewToken() => LoginCodes.GenerateLinkToken();

    public static byte[] HashToken(string token) => LoginCodes.HashLinkToken(token);

    public async Task<SubscribeOutcome> RequestAsync(
        string email, string jurisdictionCode, string culture, string consentText, string confirmToken, EmailMessage confirmation,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var outcome = await connection.QuerySingleAsync<string>(new CommandDefinition("news.Subscriber_Request", new
        {
            Email = email,
            JurisdictionCode = jurisdictionCode,
            Culture = culture,
            ConsentText = consentText,
            ConfirmTokenHash = HashToken(confirmToken),
            confirmation.Subject,
            confirmation.HtmlBody,
            confirmation.TextBody,
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return outcome switch
        {
            "queued" => SubscribeOutcome.Queued,
            "confirmed" => SubscribeOutcome.AlreadyConfirmed,
            _ => SubscribeOutcome.Throttled,
        };
    }

    public async Task<ConfirmOutcome> ConfirmAsync(string confirmToken, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var outcome = await connection.QuerySingleAsync<string>(new CommandDefinition("news.Subscriber_Confirm", new
        {
            ConfirmTokenHash = HashToken(confirmToken),
            UnsubscribeToken = NewToken(),
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return outcome switch
        {
            "confirmed" => ConfirmOutcome.Confirmed,
            "already" => ConfirmOutcome.AlreadyConfirmed,
            "expired" => ConfirmOutcome.Expired,
            _ => ConfirmOutcome.Invalid,
        };
    }

    public async Task<NewsletterSubscriber?> GetByTokenAsync(string unsubscribeToken, CancellationToken cancellationToken = default)
    {
        if (!IsTokenShaped(unsubscribeToken)) return null;
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<NewsletterSubscriber>(new CommandDefinition(
            "news.Subscriber_GetByToken", new { UnsubscribeToken = unsubscribeToken },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>The newsletter status of an address in a province ("P", "C" or "U"), with its unsubscribe token; null when never asked.</summary>
    public async Task<(string Status, string? UnsubscribeToken)?> GetByEmailAsync(string email, string jurisdictionCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<(string Status, string? UnsubscribeToken)>(new CommandDefinition(
            "news.Subscriber_GetByEmail", new { Email = email, JurisdictionCode = jurisdictionCode },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return rows.Select(r => ((string, string?)?)r).FirstOrDefault();
    }

    /// <summary>True when the token belongs to a subscriber (unsubscribed now or before).</summary>
    public async Task<bool> UnsubscribeAsync(string unsubscribeToken, CancellationToken cancellationToken = default)
    {
        if (!IsTokenShaped(unsubscribeToken)) return false;
        await using var connection = await connections.OpenAsync(cancellationToken);
        var outcome = await connection.QuerySingleAsync<string>(new CommandDefinition(
            "news.Subscriber_Unsubscribe", new { UnsubscribeToken = unsubscribeToken },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return outcome == "unsubscribed";
    }

    /// <summary>Queues a news item for every confirmed subscriber. Null when it was already sent.</summary>
    public async Task<int?> QueueIssueAsync(string jurisdictionCode, string slug, IssueText en, IssueText fr, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<int?>(new CommandDefinition("news.Issue_Queue", new
        {
            JurisdictionCode = jurisdictionCode,
            Slug = slug,
            SubjectEn = en.Subject, HtmlEn = en.Html, TextEn = en.Text, UnsubscribeUrlEn = en.UnsubscribeUrl,
            SubjectFr = fr.Subject, HtmlFr = fr.Html, TextFr = fr.Text, UnsubscribeUrlFr = fr.UnsubscribeUrl,
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Tokens are 43 URL-safe characters; anything else is not worth a database call.</summary>
    private static bool IsTokenShaped(string? token) =>
        token is { Length: >= 20 and <= 64 } && token.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}
