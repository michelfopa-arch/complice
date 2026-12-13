using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Policies;

/// <summary>One of the business's own policies in force (roadmap #40), with the title of its latest adoption.</summary>
public sealed record OwnPolicySummary
{
    public int OwnPolicyId { get; init; }
    public string? ObligationCode { get; init; }
    public int AdoptedPolicyId { get; init; }
    public DateTime AdoptedOn { get; init; }
    public string? TitleEn { get; init; }
    public string? TitleFr { get; init; }

    public string Code => OwnPolicies.Code(OwnPolicyId);
    public string Title(string culture) => OwnPolicies.InLanguage(TitleEn, TitleFr, culture);
}

/// <summary>What the owner typed for their own policy. A language counts when it has a title and a body.</summary>
public sealed record OwnPolicyInput(
    string? TitleEn, string? TitleFr, string? BodyEn, string? BodyFr, string? ObligationCode, DateOnly AdoptedOn);

public enum OwnPolicySaveStatus { Saved, InvalidDate, TextMissing, NotFound, ObligationInvalid, PlanRequired }

public sealed record OwnPolicySaveResult(OwnPolicySaveStatus Status, int? OwnPolicyId = null);

/// <summary>
/// Policies the business wrote itself (roadmap #40). Each save is an adoption that holds the text, so the policy
/// page, signing, the binder and the export reuse the template paths with <see cref="AsVersion"/>.
/// </summary>
public static class OwnPolicies
{
    public const string Prefix = "own-";
    public const int MaxTitleLength = 200;
    public const int MaxBodyLength = 40_000;

    /// <summary>The code pages use in place of a template code, for example "own-12".</summary>
    public static string Code(int ownPolicyId) => Prefix + ownPolicyId;

    /// <summary>The own policy a code names, or null for a template code.</summary>
    public static int? IdOf(string? code) =>
        code is not null && code.StartsWith(Prefix, StringComparison.Ordinal) && int.TryParse(code[Prefix.Length..], out var id) && id > 0
            ? id
            : null;

    /// <summary>The text in <paramref name="culture"/>, else in the other language (one language may be empty in Ontario).</summary>
    public static string InLanguage(string? en, string? fr, string culture) =>
        (culture == "fr" ? fr ?? en : en ?? fr) ?? "";

    /// <summary>The adoption's own text as a version without blanks, so it renders, hashes and prints like a template.</summary>
    public static TemplateVersion AsVersion(AdoptedPolicy adopted) =>
        AsVersion(adopted.OwnPolicyId ?? 0, adopted.ObligationCode, adopted.TitleEn, adopted.TitleFr, adopted.BodyEn, adopted.BodyFr, adopted.AdoptedOn);

    public static TemplateVersion AsVersion(
        int ownPolicyId, string? obligationCode, string? titleEn, string? titleFr, string? bodyEn, string? bodyFr, DateTime adoptedOn) => new()
    {
        TemplateCode = Code(ownPolicyId),
        ObligationCode = obligationCode ?? "",
        TitleEn = InLanguage(titleEn, titleFr, "en"),
        TitleFr = InLanguage(titleEn, titleFr, "fr"),
        BodyEn = InLanguage(bodyEn, bodyFr, "en"),
        BodyFr = InLanguage(bodyEn, bodyFr, "fr"),
        PublishedOn = adoptedOn,
        IsOwn = true,
    };
}

public sealed partial class PolicyData
{
    private const int OwnTextMissingError = 50107;
    private const int OwnNotFoundError = 50108;
    private const int ObligationInvalidError = 50109;

    public async Task<IReadOnlyList<OwnPolicySummary>> ListOwnAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        var rows = await connection.QueryAsync<OwnPolicySummary>(new CommandDefinition(
            "tenant.OwnPolicy_List", new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    /// <summary>Every policy in force: the adopted templates, then the business's own policies (TemplateCode "own-{id}").</summary>
    public async Task<IReadOnlyList<PolicySummary>> InForceAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        var templates = (await ListAsync(tenantId, cancellationToken)).Where(p => p.AdoptedPolicyId is not null);
        var own = (await ListOwnAsync(tenantId, cancellationToken)).Select(p => new PolicySummary
        {
            TemplateCode = p.Code,
            ObligationCode = p.ObligationCode ?? "",
            TitleEn = p.Title("en"),
            TitleFr = p.Title("fr"),
            AdoptedPolicyId = p.AdoptedPolicyId,
            AdoptedOn = p.AdoptedOn,
            IsOwn = true,
        });
        return templates.Concat(own).ToList();
    }

    /// <summary>The text of an adoption: its own text for an own policy, else the template version it adopted.</summary>
    public async Task<TemplateVersion?> VersionOfAsync(
        string jurisdictionCode, string code, AdoptedPolicy adopted, CancellationToken cancellationToken = default) =>
        adopted.OwnPolicyId is not null
            ? OwnPolicies.AsVersion(adopted)
            : await GetVersionAsync(jurisdictionCode, code, adopted.TemplateVersionId, cancellationToken);

    /// <summary>Creates an own policy (<paramref name="ownPolicyId"/> null) or saves a new wording of one.</summary>
    /// <param name="hashes">The wording in each language: employees who signed the same wording before keep their signature.</param>
    public async Task<OwnPolicySaveResult> SaveOwnAsync(
        int tenantId, int actorUserId, int? ownPolicyId, OwnPolicyInput input, ContentHashes? hashes = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var id = await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.OwnPolicy_Save", new
            {
                TenantId = tenantId,
                ActorUserId = actorUserId,
                OwnPolicyId = ownPolicyId,
                input.ObligationCode,
                input.TitleEn,
                input.TitleFr,
                input.BodyEn,
                input.BodyFr,
                AdoptedOn = input.AdoptedOn.ToDateTime(TimeOnly.MinValue),
                ContentHashEn = hashes?.En,
                ContentHashFr = hashes?.Fr,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new OwnPolicySaveResult(OwnPolicySaveStatus.Saved, id);
        }
        catch (SqlException ex) when (ex.Number is InvalidDateError or OwnTextMissingError or OwnNotFoundError
                                          or ObligationInvalidError or Billing.BillingData.PlanRequiredError)
        {
            return new OwnPolicySaveResult(ex.Number switch
            {
                InvalidDateError => OwnPolicySaveStatus.InvalidDate,
                OwnTextMissingError => OwnPolicySaveStatus.TextMissing,
                OwnNotFoundError => OwnPolicySaveStatus.NotFound,
                ObligationInvalidError => OwnPolicySaveStatus.ObligationInvalid,
                _ => OwnPolicySaveStatus.PlanRequired,
            });
        }
    }

    /// <summary>Takes an own policy out of the policies in force. False when unknown or already removed.</summary>
    public async Task<bool> RemoveOwnAsync(int tenantId, int actorUserId, int ownPolicyId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(new CommandDefinition(
            "tenant.OwnPolicy_Remove", new { TenantId = tenantId, ActorUserId = actorUserId, OwnPolicyId = ownPolicyId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken)) == 1;
    }
}
