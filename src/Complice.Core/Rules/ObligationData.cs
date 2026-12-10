using System.Data;
using System.Text.Json;
using Complice.Core.Data;
using Dapper;

namespace Complice.Core.Rules;

public sealed record ObligationSource(int ObligationId, int SortOrder, string TitleEn, string TitleFr, string UrlEn, string? UrlFr)
{
    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;

    /// <summary>The French page when there is one, else the English page.</summary>
    public string Url(string culture) => culture == "fr" && UrlFr is not null ? UrlFr : UrlEn;
}

/// <summary>An obligation that applies, in both languages (AD-15), with its official sources.</summary>
public sealed record Obligation(
    int ObligationId, string ObligationCode, string Category, int? ReviewMonths,
    string TitleEn, string TitleFr, string SummaryEn, string SummaryFr)
{
    public IReadOnlyList<ObligationSource> Sources { get; init; } = [];

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
    public string Summary(string culture) => culture == "fr" ? SummaryFr : SummaryEn;
}

/// <summary>Calls the rules engine procedures (AD-3, AD-6).</summary>
public sealed class ObligationData(SqlConnectionFactory connections)
{
    /// <summary>The obligations that apply today to a business, from its saved setup answers.</summary>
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

    private static DateTime? ToDate(DateOnly? date) => date?.ToDateTime(TimeOnly.MinValue);

    private static async Task<IReadOnlyList<Obligation>> ReadAsync(
        IDbConnection connection, string procedure, object parameters, CancellationToken cancellationToken)
    {
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        var obligations = (await results.ReadAsync<Obligation>()).AsList();
        var sources = (await results.ReadAsync<ObligationSource>()).ToLookup(s => s.ObligationId);
        return obligations.Select(o => o with { Sources = sources[o.ObligationId].ToList() }).ToList();
    }
}
