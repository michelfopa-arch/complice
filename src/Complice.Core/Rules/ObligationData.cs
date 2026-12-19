using System.Data;
using System.Text.Json;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Rules;

public sealed record ObligationSource(int ObligationId, int SortOrder, string TitleEn, string TitleFr, string UrlEn, string? UrlFr)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private ObligationSource() : this(0, 0, "", "", "", null) { }

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;

    /// <summary>The French page when there is one, else the English page.</summary>
    public string Url(string culture) => culture == "fr" && UrlFr is not null ? UrlFr : UrlEn;
}

/// <summary>Where a business stands on an obligation (see rules.Obligation_EvaluateForTenant).</summary>
public static class ObligationStatus
{
    public const string Missing = "missing";
    public const string Done = "done";
    public const string ReviewDue = "review_due";
    public const string Changed = "changed";
}

/// <summary>The Ontario obligations to have a program that carries out a policy (legal review 2026-12-19, A1). Complice
/// has a template for each policy, never for its program: the owner marks the program done.</summary>
public static class PolicyPrograms
{
    private static readonly Dictionary<string, string> ProgramOf = new()
    {
        ["ohs_policy"] = "ohs_program",
        ["violence_policy"] = "violence_program",
        ["harassment_policy"] = "harassment_program",
    };

    public static bool IsProgram(string obligationCode) => ProgramOf.ContainsValue(obligationCode);

    /// <summary>The program of a policy's obligation that the business still has to mark done; null when there is none,
    /// as in Québec, where no such obligation is in the list.</summary>
    public static Obligation? StillToDo(IEnumerable<Obligation> applying, string? policyObligationCode) =>
        policyObligationCode is not null && ProgramOf.TryGetValue(policyObligationCode, out var program)
            ? applying.FirstOrDefault(o => o.ObligationCode == program && o.Status == ObligationStatus.Missing)
            : null;
}

/// <summary>An obligation that applies, in both languages (AD-15), with its official sources.
/// For a business, also its status; for unsaved answers the status stays "missing".</summary>
public sealed record Obligation
{
    public int ObligationId { get; init; }
    public string ObligationCode { get; init; } = "";
    public string Category { get; init; } = "";
    public int? ReviewMonths { get; init; }
    public string TitleEn { get; init; } = "";
    public string TitleFr { get; init; } = "";
    public string SummaryEn { get; init; } = "";
    public string SummaryFr { get; init; } = "";
    public string Status { get; init; } = ObligationStatus.Missing;
    public DateTime? CompletedOn { get; init; }
    public DateTime? NextReviewOn { get; init; }
    /// <summary>For an obligation not done yet: the rule's deadline, if it has one.</summary>
    public DateTime? DueOn { get; init; }
    public IReadOnlyList<ObligationSource> Sources { get; init; } = [];
    /// <summary>Why it appears (roadmap #94): the answers that match its conditions. Empty when it has no condition,
    /// so it may apply to every employer of the province.</summary>
    public IReadOnlyList<ObligationConditionText> Reasons { get; init; } = [];

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
    public string Summary(string culture) => culture == "fr" ? SummaryFr : SummaryEn;
    public bool IsDone => Status == ObligationStatus.Done;
}

/// <summary>One allowed answer that makes an obligation apply, with the question it answers.</summary>
public sealed record ObligationConditionText(
    int ObligationId, string QuestionCode, int QuestionOrder, string QuestionEn, string QuestionFr,
    string OptionCode, int OptionOrder, string OptionEn, string OptionFr)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private ObligationConditionText() : this(0, "", 0, "", "", "", 0, "", "") { }

    public string Question(string culture) => culture == "fr" ? QuestionFr : QuestionEn;
    public string Option(string culture) => culture == "fr" ? OptionFr : OptionEn;
}

/// <summary>A policy template that helps meet an obligation.</summary>
public sealed record ObligationTemplate(string ObligationCode, string TemplateCode, string TitleEn, string TitleFr)
{
    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
}

/// <summary>An obligation as the public pages show it: who it applies to, since when, and how Complice helps.</summary>
public sealed record PublicObligation
{
    public int ObligationId { get; init; }
    public string ObligationCode { get; init; } = "";
    public string Category { get; init; } = "";
    public int SortOrder { get; init; }
    public int? ReviewMonths { get; init; }
    public DateTime EffectiveFrom { get; init; }
    public DateTime? NextVersionFrom { get; init; }
    public string TitleEn { get; init; } = "";
    public string TitleFr { get; init; } = "";
    public string SummaryEn { get; init; } = "";
    public string SummaryFr { get; init; } = "";
    public IReadOnlyList<ObligationSource> Sources { get; init; } = [];
    public IReadOnlyList<ObligationConditionText> Conditions { get; init; } = [];
    public IReadOnlyList<ObligationTemplate> Templates { get; init; } = [];

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
    public string Summary(string culture) => culture == "fr" ? SummaryFr : SummaryEn;

    /// <summary>Address segment: "job_postings" → "job-postings".</summary>
    public string Slug => ToSlug(ObligationCode);

    public static string ToSlug(string obligationCode) => obligationCode.Replace('_', '-');
    public static string FromSlug(string slug) => slug.ToLowerInvariant().Replace('-', '_');
}

/// <summary>One recorded change of an obligation's status (insert-only, AD-7).</summary>
public sealed record EvidenceEntry(
    int EvidenceId, bool IsDone, DateTime? CompletedOn, string? Note, DateTime RecordedUtc, string RecordedBy, DateTime RuleVersionFrom,
    string? RecordedByName = null);

public enum RecordEvidenceStatus { Recorded, NotApplicable, InvalidDate }

/// <summary>Calls the rules engine and evidence procedures (AD-3, AD-6, AD-7).</summary>
public sealed class ObligationData(SqlConnectionFactory connections)
{
    private const int NotApplicableError = 50030;
    private const int InvalidDateError = 50031;

    /// <summary>The obligations that apply to a business, with their status.</summary>
    public async Task<IReadOnlyList<Obligation>> ForTenantAsync(int tenantId, DateOnly? asOf = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await ReadAsync(connection, "rules.Obligation_EvaluateForTenant",
            new { TenantId = tenantId, AsOf = ToDate(asOf) }, cancellationToken);
    }

    /// <summary>The obligations for answers that are not saved, such as the public quiz.</summary>
    public async Task<IReadOnlyList<Obligation>> ForAnswersAsync(
        string jurisdictionCode, IReadOnlyDictionary<string, string> answers, DateOnly? asOf = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await ReadAsync(connection, "rules.Obligation_EvaluateForAnswers", new
        {
            JurisdictionCode = jurisdictionCode,
            AnswersJson = JsonSerializer.Serialize(answers.Select(a => new { q = a.Key, o = a.Value })),
            AsOf = ToDate(asOf),
        }, cancellationToken);
    }

    /// <summary>Every obligation of a jurisdiction for the public pages, in display order.</summary>
    public async Task<IReadOnlyList<PublicObligation>> PublicListAsync(
        string jurisdictionCode, DateOnly? asOf = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            "rules.Obligation_ListPublic", new { JurisdictionCode = jurisdictionCode, AsOf = ToDate(asOf) },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        var obligations = (await results.ReadAsync<PublicObligation>()).AsList();
        var sources = (await results.ReadAsync<ObligationSource>()).ToLookup(s => s.ObligationId);
        var conditions = (await results.ReadAsync<ObligationConditionText>()).ToLookup(c => c.ObligationId);
        var templates = (await results.ReadAsync<ObligationTemplate>()).ToLookup(t => t.ObligationCode);
        return obligations.Select(o => o with
        {
            Sources = sources[o.ObligationId].ToList(),
            Conditions = conditions[o.ObligationId].ToList(),
            Templates = templates[o.ObligationCode].ToList(),
        }).ToList();
    }

    /// <summary>Records that an obligation is done on <paramref name="completedOn"/>, or not done (null date).</summary>
    public async Task<RecordEvidenceStatus> RecordAsync(
        int tenantId, int actorUserId, int obligationId, bool isDone, DateOnly? completedOn, string? note,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition("tenant.ObligationEvidence_Record", new
            {
                TenantId = tenantId,
                ActorUserId = actorUserId,
                ObligationId = obligationId,
                IsDone = isDone,
                CompletedOn = ToDate(completedOn),
                Note = note,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return RecordEvidenceStatus.Recorded;
        }
        catch (SqlException ex) when (ex.Number is NotApplicableError or InvalidDateError)
        {
            return ex.Number == NotApplicableError ? RecordEvidenceStatus.NotApplicable : RecordEvidenceStatus.InvalidDate;
        }
    }

    /// <summary>Everything recorded for one obligation of a business, newest first.</summary>
    public async Task<IReadOnlyList<EvidenceEntry>> HistoryAsync(int tenantId, string obligationCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        var rows = await connection.QueryAsync<EvidenceEntry>(new CommandDefinition(
            "tenant.ObligationEvidence_List", new { TenantId = tenantId, ObligationCode = obligationCode },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    private static DateTime? ToDate(DateOnly? date) => date?.ToDateTime(TimeOnly.MinValue);

    private static async Task<IReadOnlyList<Obligation>> ReadAsync(
        IDbConnection connection, string procedure, object parameters, CancellationToken cancellationToken)
    {
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        var obligations = (await results.ReadAsync<Obligation>()).AsList();
        var sources = (await results.ReadAsync<ObligationSource>()).ToLookup(s => s.ObligationId);
        var reasons = (await results.ReadAsync<ObligationConditionText>()).ToLookup(r => r.ObligationId);
        return obligations.Select(o => o with
        {
            Sources = sources[o.ObligationId].ToList(),
            Reasons = reasons[o.ObligationId].ToList(),
        }).ToList();
    }
}
