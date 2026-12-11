using System.Data;
using Complice.Core.Data;
using Dapper;

namespace Complice.Core.Policies;

public sealed record QuizChoice(string ChoiceCode, string TextEn, string TextFr, bool IsCorrect)
{
    public string Text(string culture) => culture == "fr" ? TextFr : TextEn;
}

/// <summary>A question an employee answers before signing a policy, to show they understood it.</summary>
public sealed record QuizQuestion(
    string QuestionCode, string PromptEn, string PromptFr, string ExplanationEn, string ExplanationFr, IReadOnlyList<QuizChoice> Choices)
{
    public string Prompt(string culture) => culture == "fr" ? PromptFr : PromptEn;
    public string Explanation(string culture) => culture == "fr" ? ExplanationFr : ExplanationEn;

    public bool IsAnsweredCorrectly(IReadOnlyDictionary<string, string>? answers) =>
        answers is not null && answers.TryGetValue(QuestionCode, out var given) && Choices.Any(c => c.IsCorrect && c.ChoiceCode == given);
}

/// <summary>Reads the quiz of a policy template (rules.PolicyQuestion). The signing procedure checks the answers again.</summary>
public sealed class PolicyQuiz(SqlConnectionFactory connections)
{
    /// <summary>The questions in order; empty when the policy has no quiz.</summary>
    public async Task<IReadOnlyList<QuizQuestion>> ForTemplateAsync(string jurisdictionCode, string templateCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<Row>(new CommandDefinition("rules.PolicyQuestion_List",
            new { JurisdictionCode = jurisdictionCode, TemplateCode = templateCode },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return rows
            .GroupBy(r => r.QuestionCode)
            .Select(g => new QuizQuestion(g.Key, g.First().PromptEn, g.First().PromptFr, g.First().ExplanationEn, g.First().ExplanationFr,
                g.Select(r => new QuizChoice(r.ChoiceCode, r.TextEn, r.TextFr, r.IsCorrect)).ToList()))
            .ToList();
    }

    /// <summary>The codes of the questions not answered correctly.</summary>
    public static IReadOnlyList<string> Wrong(IEnumerable<QuizQuestion> questions, IReadOnlyDictionary<string, string>? answers) =>
        questions.Where(q => !q.IsAnsweredCorrectly(answers)).Select(q => q.QuestionCode).ToList();

    private sealed record Row
    {
        public string QuestionCode { get; init; } = "";
        public string PromptEn { get; init; } = "";
        public string PromptFr { get; init; } = "";
        public string ExplanationEn { get; init; } = "";
        public string ExplanationFr { get; init; } = "";
        public string ChoiceCode { get; init; } = "";
        public string TextEn { get; init; } = "";
        public string TextFr { get; init; } = "";
        public bool IsCorrect { get; init; }
    }
}
