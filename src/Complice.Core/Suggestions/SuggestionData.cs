using System.Data;
using System.Net;
using Complice.Core.Data;
using Complice.Core.Email;
using Dapper;

namespace Complice.Core.Suggestions;

public enum SuggestOutcome { Saved, Busy }

/// <summary>Questions visitors suggest for new public pages (ops.QuestionSuggestion).</summary>
public sealed class SuggestionData(SqlConnectionFactory connections)
{
    public const int MinLength = 10;
    public const int MaxLength = 1000;

    /// <summary>Trims and collapses spaces; false when too short or too long.</summary>
    public static bool TryClean(string? input, out string question)
    {
        question = string.Join(' ', (input ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return question.Length is >= MinLength and <= MaxLength;
    }

    /// <summary>Only a local path such as "/en/guides/vacation-pay" is kept; anything else is dropped.</summary>
    public static string? CleanPath(string? path) =>
        path is { Length: > 1 and <= 200 } && path[0] == '/' && !path.StartsWith("//", StringComparison.Ordinal)
            && path.All(c => char.IsAsciiLetterOrDigit(c) || c is '/' or '-' or '_') ? path : null;

    /// <summary>The notice to the support address, in English: it is for the operator. Nobody to reply to: no email is asked for.</summary>
    public static EmailMessage Notice(string to, string jurisdictionCode, string culture, string question, string? pagePath, string? siteUrl)
    {
        var page = CleanPath(pagePath) ?? "-";
        var admin = siteUrl is null ? null : $"{siteUrl.TrimEnd('/')}/en/admin#suggestions";
        var text = $"Question: {question}\nLanguage: {culture}\nPage: {page}\n\nNo name or email was asked for, so there is nobody to reply to.\n"
            + (admin is null ? "" : $"Mark it published or dismissed: {admin}\n");
        var html = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:620px">
              <p style="border-left:3px solid {EmailBrand.Color(jurisdictionCode)};padding-left:12px">{WebUtility.HtmlEncode(question)}</p>
              <p><b>Language:</b> {culture}<br><b>Page:</b> {WebUtility.HtmlEncode(page)}</p>
              <p>No name or email was asked for, so there is nobody to reply to.</p>
              {(admin is null ? "" : $"<p><a href=\"{WebUtility.HtmlEncode(admin)}\">Mark it published or dismissed</a></p>")}
            </div>
            """;
        return new EmailMessage(to, $"[Complice {jurisdictionCode}] Suggested question: {(question.Length > 80 ? question[..80] + "…" : question)}", html, text);
    }

    /// <param name="notice">The email to the support address, or null to save the question only.</param>
    public async Task<SuggestOutcome> CreateAsync(
        string jurisdictionCode, string culture, string question, string? pagePath, EmailMessage? notice = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var outcome = await connection.QuerySingleAsync<string>(new CommandDefinition("ops.QuestionSuggestion_Create", new
        {
            JurisdictionCode = jurisdictionCode,
            Culture = culture,
            Question = question,
            PagePath = CleanPath(pagePath),
            NotifyTo = notice?.To,
            notice?.Subject,
            notice?.HtmlBody,
            notice?.TextBody,
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return outcome == "saved" ? SuggestOutcome.Saved : SuggestOutcome.Busy;
    }
}
