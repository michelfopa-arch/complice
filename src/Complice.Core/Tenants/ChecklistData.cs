using System.Data;
using Complice.Core.Data;
using Dapper;

namespace Complice.Core.Tenants;

public sealed record ChecklistStep(string Code, bool Done);

/// <summary>What a new business has done so far (tenant.Checklist_Get), for the first-run checklist (roadmap #16).</summary>
public sealed record Checklist(DateTime? ChecklistHiddenUtc, int PoliciesAdopted, string? FirstTemplateCode, int Employees, int SignatureRequests)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private Checklist() : this(null, 0, null, 0, 0) { }

    /// <summary>In order: answer the questions (done once the business exists), adopt a policy, add employees, send for signature.</summary>
    public IReadOnlyList<ChecklistStep> Steps =>
    [
        new("answer", true),
        new("adopt", PoliciesAdopted > 0),
        new("employees", Employees > 0),
        new("sign", SignatureRequests > 0),
    ];

    public int DoneCount => Steps.Count(s => s.Done);
    public bool IsComplete => Steps.All(s => s.Done);

    /// <summary>The first step not done: the one the checklist highlights.</summary>
    public string? NextStep => Steps.FirstOrDefault(s => !s.Done)?.Code;

    /// <summary>Shown until every step is done or someone hides it.</summary>
    public bool IsVisible => ChecklistHiddenUtc is null && !IsComplete;
}

public sealed class ChecklistData(SqlConnectionFactory connections)
{
    public async Task<Checklist?> GetAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<Checklist>(new CommandDefinition(
            "tenant.Checklist_Get", new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    public async Task HideAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            "tenant.Checklist_Hide", new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}
