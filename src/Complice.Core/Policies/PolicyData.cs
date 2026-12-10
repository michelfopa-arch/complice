using System.Data;
using System.Text.Json;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Policies;

/// <summary>A template in the business's list, with its latest adoption.</summary>
public sealed record PolicySummary
{
    public string TemplateCode { get; init; } = "";
    public string ObligationCode { get; init; } = "";
    public string TitleEn { get; init; } = "";
    public string TitleFr { get; init; } = "";
    public string CurrentVersionLabel { get; init; } = "";
    public DateTime CurrentPublishedOn { get; init; }
    /// <summary>A version announced for a later date, if any.</summary>
    public string? NextVersionLabel { get; init; }
    public DateTime? NextPublishedOn { get; init; }
    public bool IsRequired { get; init; }
    public int? AdoptedPolicyId { get; init; }
    public DateTime? AdoptedOn { get; init; }
    public string? AdoptedVersionLabel { get; init; }
    public bool IsOutdated { get; init; }

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
}

public sealed record TemplateField(
    string FieldCode, int SortOrder, string LabelEn, string LabelFr, string? HintEn, string? HintFr,
    bool IsRequired, int MaxLength, string? DefaultValue)
{
    public string Label(string culture) => culture == "fr" ? LabelFr : LabelEn;
    public string? Hint(string culture) => culture == "fr" ? HintFr : HintEn;
}

/// <summary>A published template version: immutable text in both languages, and its blanks.</summary>
public sealed record TemplateVersion
{
    public int TemplateVersionId { get; init; }
    public string TemplateCode { get; init; } = "";
    public string ObligationCode { get; init; } = "";
    public string TitleEn { get; init; } = "";
    public string TitleFr { get; init; } = "";
    public string VersionLabel { get; init; } = "";
    public DateTime PublishedOn { get; init; }
    public string BodyEn { get; init; } = "";
    public string BodyFr { get; init; } = "";
    public string? ChangeSummaryEn { get; init; }
    public string? ChangeSummaryFr { get; init; }
    public IReadOnlyList<TemplateField> Fields { get; init; } = [];

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
    public string Body(string culture) => culture == "fr" ? BodyFr : BodyEn;
    public string? ChangeSummary(string culture) => culture == "fr" ? ChangeSummaryFr : ChangeSummaryEn;
}

/// <summary>A template version without its text: when it was published and why.</summary>
public sealed record TemplateVersionInfo
{
    public int TemplateVersionId { get; init; }
    public string VersionLabel { get; init; } = "";
    public DateTime PublishedOn { get; init; }
    public string? ChangeSummaryEn { get; init; }
    public string? ChangeSummaryFr { get; init; }

    public string? ChangeSummary(string culture) => culture == "fr" ? ChangeSummaryFr : ChangeSummaryEn;
}

/// <summary>The policy in force: a business's latest adoption of a template.</summary>
public sealed record AdoptedPolicy
{
    public int AdoptedPolicyId { get; init; }
    public int TemplateVersionId { get; init; }
    public string ValuesJson { get; init; } = "{}";
    public DateTime AdoptedOn { get; init; }
    public DateTime AdoptedUtc { get; init; }
    public string AdoptedBy { get; init; } = "";
    public string LegalName { get; init; } = "";

    public Dictionary<string, string?> Values =>
        JsonSerializer.Deserialize<Dictionary<string, string?>>(ValuesJson) ?? [];
}

public enum AdoptStatus { Adopted, FieldsMissing, InvalidDate, NotCurrent, PlanRequired }

/// <summary>Dates and text kept with a business's answers.</summary>
public static class PolicyValues
{
    /// <summary>
    /// The date the policy was first prepared (yyyy-MM-dd): kept from the earlier adoption, else the earlier
    /// adoption's date, else this adoption's date.
    /// </summary>
    public static string PreparedOn(AdoptedPolicy? previous, DateOnly adoptedOn)
    {
        if (previous?.Values.GetValueOrDefault(TemplateRenderer.PreparedOnField) is { } kept
            && DateOnly.TryParseExact(kept, "yyyy-MM-dd", out _))
            return kept;
        return (previous is null ? adoptedOn : DateOnly.FromDateTime(previous.AdoptedOn)).ToString("yyyy-MM-dd");
    }

    /// <summary>An answer as one line of text, cut to the field's length: line breaks typed in a box become spaces.</summary>
    public static string Clean(string? value, int maxLength)
    {
        var text = System.Text.RegularExpressions.Regex.Replace(value ?? "", @"\s+", " ").Trim();
        return text.Length > maxLength ? text[..maxLength] : text;
    }
}

public sealed record AdoptResult(AdoptStatus Status, int? AdoptedPolicyId = null);

/// <summary>Calls the template and adoption procedures (AD-3, AD-6, AD-7).</summary>
public sealed class PolicyData(SqlConnectionFactory connections)
{
    private const int InvalidDateError = 50031;
    private const int FieldsMissingError = 50040;
    private const int NotCurrentError = 50041;

    public async Task<IReadOnlyList<PolicySummary>> ListAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        var rows = await connection.QueryAsync<PolicySummary>(new CommandDefinition(
            "tenant.Policy_List", new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    /// <summary>A template version with its fields; the current version when <paramref name="templateVersionId"/> is null.</summary>
    public async Task<TemplateVersion?> GetVersionAsync(
        string jurisdictionCode, string templateCode, int? templateVersionId = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            "rules.TemplateVersion_Get",
            new { JurisdictionCode = jurisdictionCode, TemplateCode = templateCode, TemplateVersionId = templateVersionId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        var version = await results.ReadSingleOrDefaultAsync<TemplateVersion>();
        var fields = (await results.ReadAsync<TemplateField>()).AsList();
        return version is null ? null : version with { Fields = fields };
    }

    /// <summary>Every version of a template, oldest first, including any announced for a later date.</summary>
    public async Task<IReadOnlyList<TemplateVersionInfo>> HistoryAsync(
        string jurisdictionCode, string templateCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<TemplateVersionInfo>(new CommandDefinition(
            "rules.TemplateVersion_History", new { JurisdictionCode = jurisdictionCode, TemplateCode = templateCode },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    /// <summary>
    /// The versions a business skips by moving from <paramref name="adoptedVersionId"/> to <paramref name="currentVersionId"/>,
    /// oldest first, so each reason for the change can be shown.
    /// </summary>
    public static IReadOnlyList<TemplateVersionInfo> Between(
        IReadOnlyList<TemplateVersionInfo> history, int adoptedVersionId, int currentVersionId)
    {
        var start = history.ToList().FindIndex(v => v.TemplateVersionId == adoptedVersionId);
        var end = history.ToList().FindIndex(v => v.TemplateVersionId == currentVersionId);
        return start < 0 || end <= start ? [] : history.Skip(start + 1).Take(end - start).ToList();
    }

    public async Task<AdoptedPolicy?> GetLatestAdoptionAsync(int tenantId, string templateCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<AdoptedPolicy>(new CommandDefinition(
            "tenant.AdoptedPolicy_GetLatest", new { TenantId = tenantId, TemplateCode = templateCode },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Adopts a template version. Also marks its obligation done on <paramref name="adoptedOn"/> when it applies.</summary>
    public async Task<AdoptResult> AdoptAsync(
        int tenantId, int actorUserId, int templateVersionId, IReadOnlyDictionary<string, string> values, DateOnly adoptedOn,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var id = await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.Policy_Adopt", new
            {
                TenantId = tenantId,
                ActorUserId = actorUserId,
                TemplateVersionId = templateVersionId,
                ValuesJson = JsonSerializer.Serialize(values),
                AdoptedOn = adoptedOn.ToDateTime(TimeOnly.MinValue),
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new AdoptResult(AdoptStatus.Adopted, id);
        }
        catch (SqlException ex) when (ex.Number is InvalidDateError or FieldsMissingError or NotCurrentError or Billing.BillingData.PlanRequiredError)
        {
            return new AdoptResult(ex.Number switch
            {
                InvalidDateError => AdoptStatus.InvalidDate,
                FieldsMissingError => AdoptStatus.FieldsMissing,
                Billing.BillingData.PlanRequiredError => AdoptStatus.PlanRequired,
                _ => AdoptStatus.NotCurrent,
            });
        }
    }
}
