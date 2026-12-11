using System.Data;
using Complice.Core.Data;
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

    public async Task<SuggestOutcome> CreateAsync(
        string jurisdictionCode, string culture, string question, string? pagePath, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var outcome = await connection.QuerySingleAsync<string>(new CommandDefinition("ops.QuestionSuggestion_Create", new
        {
            JurisdictionCode = jurisdictionCode,
            Culture = culture,
            Question = question,
            PagePath = CleanPath(pagePath),
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return outcome == "saved" ? SuggestOutcome.Saved : SuggestOutcome.Busy;
    }
}
