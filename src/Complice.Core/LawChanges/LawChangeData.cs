using Complice.Core.Data;
using Complice.Core.Policies;
using Dapper;

namespace Complice.Core.LawChanges;

/// <summary>A rule version as it is in the database, to start a change from.</summary>
public sealed record CurrentRule(
    int ObligationId, string Category, int SortOrder, DateTime EffectiveFrom, DateTime? EffectiveTo, int? ReviewMonths, DateTime? DueOn,
    string TitleEn, string TitleFr, string SummaryEn, string SummaryFr);

/// <summary>
/// What the law-change tool (scripts/law-change.ps1) needs from the local database: the current text to start from,
/// the checks a file alone cannot make, and how many businesses a change reaches. Development tool only: the web app
/// never uses it. Reads reference data (rules schema) and, for the counts, the operator connection (AD-23).
/// </summary>
public sealed class LawChangeData(SqlConnectionFactory connections)
{
    private readonly PolicyData _policies = new(connections);

    public Task<TemplateVersion?> CurrentTemplateAsync(string jurisdiction, string template, CancellationToken cancellationToken = default) =>
        _policies.GetVersionAsync(jurisdiction, template, cancellationToken: cancellationToken);

    /// <summary>The rule version in force now (or the latest one), with its conditions and sources.</summary>
    public async Task<(CurrentRule Rule, List<LawChangeCondition> Conditions, List<LawChangeSource> Sources)?> CurrentRuleAsync(
        string jurisdiction, string obligation, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var rule = await connection.QueryFirstOrDefaultAsync<CurrentRule>(new CommandDefinition("""
            SELECT TOP (1) [ObligationId], [Category], [SortOrder], [EffectiveFrom], [EffectiveTo], [ReviewMonths], [DueOn],
                   [TitleEn], [TitleFr], [SummaryEn], [SummaryFr]
            FROM [rules].[Obligation]
            WHERE [JurisdictionCode] = @Jurisdiction AND [ObligationCode] = @Obligation
            ORDER BY CASE WHEN [EffectiveTo] IS NULL THEN 0 ELSE 1 END, [EffectiveFrom] DESC
            """, new { Jurisdiction = jurisdiction, Obligation = obligation }, cancellationToken: cancellationToken));
        if (rule is null) return null;
        var conditions = (await connection.QueryAsync<LawChangeCondition>(new CommandDefinition(
            "SELECT [QuestionCode] AS [Question], [OptionCode] AS [Option] FROM [rules].[ObligationCondition] WHERE [ObligationId] = @Id ORDER BY [QuestionCode], [OptionCode]",
            new { Id = rule.ObligationId }, cancellationToken: cancellationToken))).AsList();
        var sources = (await connection.QueryAsync<LawChangeSource>(new CommandDefinition(
            "SELECT [TitleEn], [TitleFr], [UrlEn], [UrlFr] FROM [rules].[ObligationSource] WHERE [ObligationId] = @Id ORDER BY [SortOrder]",
            new { Id = rule.ObligationId }, cancellationToken: cancellationToken))).AsList();
        return (rule, conditions, sources);
    }

    /// <summary>Checks against what is already published. A template version already in the database (built and
    /// published before) is not checked again: newer versions published since would otherwise fail it.</summary>
    public async Task<IReadOnlyList<string>> CheckAsync(LawChange change, CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();
        await using var connection = await connections.OpenAsync(cancellationToken);
        if (change.Kind == LawChange.TemplateKind)
        {
            var versions = (await connection.QueryAsync<(string VersionLabel, DateTime PublishedOn)>(new CommandDefinition("""
                SELECT v.[VersionLabel], v.[PublishedOn]
                FROM [rules].[TemplateVersion] v JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
                WHERE t.[JurisdictionCode] = @Jurisdiction AND t.[TemplateCode] = @Template
                """, new { change.Jurisdiction, change.Template }, cancellationToken: cancellationToken))).AsList();
            if (versions.Count == 0)
            {
                errors.Add($"there is no template \"{change.Template}\" in {change.Jurisdiction}. A new template is added in Seed/TemplatesOntario.sql.");
                return errors;
            }
            // A version already published was checked when it was added: a later version beside it is no error.
            if (versions.Any(v => v.VersionLabel == change.VersionLabel)) return errors;
            var others = versions.ToList();
            if (others.Any(v => CompareLabels(v.VersionLabel, change.VersionLabel!) >= 0))
                errors.Add($"versionLabel {change.VersionLabel} must come after {string.Join(", ", others.Select(v => v.VersionLabel))}.");
            if (change.PublishedOn is { } on && others.Any(v => DateOnly.FromDateTime(v.PublishedOn) > on))
                errors.Add($"publishedOn {on:yyyy-MM-dd} is before an earlier version's date.");
        }
        else if (change.Kind == LawChange.RuleKind)
        {
            var rows = (await connection.QueryAsync<DateTime>(new CommandDefinition(
                "SELECT [EffectiveFrom] FROM [rules].[Obligation] WHERE [JurisdictionCode] = @Jurisdiction AND [ObligationCode] = @Obligation",
                new { change.Jurisdiction, change.Obligation }, cancellationToken: cancellationToken))).Select(DateOnly.FromDateTime).ToList();
            if (rows.Count == 0)
                errors.Add($"there is no rule \"{change.Obligation}\" in {change.Jurisdiction}. A new rule is added in Seed/ObligationsOntario.sql.");
            else if (change.EffectiveFrom is { } from && rows.Where(r => r != from).Any(r => r >= from))
                errors.Add($"effectiveFrom {from:yyyy-MM-dd} must come after the current version ({rows.Max():yyyy-MM-dd}).");
            foreach (var c in change.Conditions)
            {
                var exists = await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
                    "SELECT CAST(COUNT(*) AS BIT) FROM [rules].[ProfileOption] WHERE [JurisdictionCode] = @Jurisdiction AND [QuestionCode] = @Question AND [OptionCode] = @Option",
                    new { change.Jurisdiction, c.Question, c.Option }, cancellationToken: cancellationToken));
                if (!exists) errors.Add($"condition {c.Question} = {c.Option} is not an answer of the business questions.");
            }
        }
        return errors;
    }

    /// <summary>Businesses that adopted an earlier version of the template: they will be asked to update.</summary>
    public async Task<int> BusinessesOnTemplateAsync(string jurisdiction, string template, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForOperatorAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(DISTINCT p.[TenantId])
            FROM [tenant].[AdoptedPolicy] p
            JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = p.[TemplateVersionId]
            JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
            WHERE t.[JurisdictionCode] = @Jurisdiction AND t.[TemplateCode] = @Template
            """, new { Jurisdiction = jurisdiction, Template = template }, cancellationToken: cancellationToken));
    }

    /// <summary>"2026.1" before "2026.2" before "2026.10" before "2027.1".</summary>
    public static int CompareLabels(string a, string b)
    {
        static (int, int) Parts(string label) => label.Split('.') is [var y, var n] && int.TryParse(y, out var yy) && int.TryParse(n, out var nn) ? (yy, nn) : (0, 0);
        return Parts(a).CompareTo(Parts(b));
    }
}
