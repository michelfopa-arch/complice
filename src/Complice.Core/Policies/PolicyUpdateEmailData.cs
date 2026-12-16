using System.Data;
using System.Text.Json;
using Complice.Core.Data;
using Complice.Core.Reminders;
using Dapper;

namespace Complice.Core.Policies;

/// <summary>The business a policy update notice is for.</summary>
public sealed record PolicyUpdateBusiness(string JurisdictionCode, string LegalName, string PreferredCulture, bool RemindersEnabled)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private PolicyUpdateBusiness() : this("", "", "en", false) { }
}

/// <summary>
/// One adopted policy on an earlier version of its template, and the new version that replaces it. Signed: active
/// employees who signed the version in force. ToSign and ToSignNames: those who will be asked to sign the new version
/// once it is adopted (everyone whose signature stops counting because the text in their language changes, and
/// everyone who never signed).
/// </summary>
public sealed record PolicyUpdateItem
{
    public int TemplateVersionId { get; init; }
    public string TemplateCode { get; init; } = "";
    public string TitleEn { get; init; } = "";
    public string TitleFr { get; init; } = "";
    public string AdoptedVersionLabel { get; init; } = "";
    public DateTime AdoptedOn { get; init; }
    public string VersionLabel { get; init; } = "";
    public DateTime PublishedOn { get; init; }
    public string? ChangeSummaryEn { get; init; }
    public string? ChangeSummaryFr { get; init; }
    public int Signed { get; init; }
    public int ToSign { get; init; }
    public IReadOnlyList<string> ToSignNames { get; init; } = [];

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
    public string? ChangeSummary(string culture) => culture == "fr" ? ChangeSummaryFr : ChangeSummaryEn;
}

/// <summary>
/// What one business's notice says: the versions it is checked against (all recorded, so none is checked twice) and,
/// grouped in one email, its policies they replace. <see cref="Business"/> is null for an archived business.
/// </summary>
public sealed record PolicyUpdateNotice(
    PolicyUpdateBusiness? Business, IReadOnlyList<int> CheckedVersionIds, IReadOnlyList<PolicyUpdateItem> Items)
{
    public bool IsEmpty => Items.Count == 0;
}

/// <summary>
/// The email sent when a template version a business adopted is replaced by a new one (roadmap #72): one email per
/// business covering all its affected policies, never twice for the same version (ops.PolicyUpdateEmail).
/// </summary>
public sealed class PolicyUpdateEmailData(SqlConnectionFactory connections)
{
    /// <summary>Businesses with a newly published template version they were not checked against yet.</summary>
    public async Task<IReadOnlyList<int>> ListDueAsync(DateOnly? today = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<int>(new CommandDefinition(
            "ops.PolicyUpdateEmail_ListDue", new { Today = ToDate(today) },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<PolicyUpdateNotice> NextAsync(int tenantId, DateOnly? today = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            "tenant.PolicyUpdateEmail_Next", new { TenantId = tenantId, Today = ToDate(today) },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        var business = await results.ReadSingleOrDefaultAsync<PolicyUpdateBusiness>();
        var versions = (await results.ReadAsync<int>()).AsList();
        var items = (await results.ReadAsync<PolicyUpdateItem>()).AsList();
        var names = (await results.ReadAsync<(int TemplateVersionId, string FullName)>()).ToLookup(n => n.TemplateVersionId, n => n.FullName);
        return new PolicyUpdateNotice(business, versions, items.Select(i => i with { ToSignNames = names[i.TemplateVersionId].ToList() }).ToList());
    }

    /// <summary>
    /// Records the versions checked and queues the emails (one per person; [] when none concerns the business or it
    /// turned reminders off). Only users who keep reminder emails on are queued. Null when another run already
    /// recorded one of these versions: the notice is never sent twice.
    /// </summary>
    public async Task<int?> RecordAsync(
        int tenantId, string? jurisdictionCode, IReadOnlyList<int> checkedVersionIds, IReadOnlyCollection<int> affectedVersionIds,
        IEnumerable<ReminderEmail> emails, DateTime? nowUtc = null, CancellationToken cancellationToken = default)
    {
        var versions = JsonSerializer.Serialize(checkedVersionIds.Select(id => new { id, affected = affectedVersionIds.Contains(id) }));
        var json = JsonSerializer.Serialize(emails.Select(e => new { to = e.To, subject = e.Subject, html = e.HtmlBody, text = e.TextBody, unsubscribe = e.UnsubscribeUrl }));
        await using var connection = await connections.OpenAsync(cancellationToken);
        var queued = await connection.QuerySingleAsync<int>(new CommandDefinition("ops.PolicyUpdateEmail_Record",
            new { TenantId = tenantId, JurisdictionCode = jurisdictionCode, VersionsJson = versions, EmailsJson = json, Now = nowUtc },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return queued < 0 ? null : queued;
    }

    private static DateTime? ToDate(DateOnly? day) => day?.ToDateTime(TimeOnly.MinValue);
}
