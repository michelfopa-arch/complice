using System.Data;
using Complice.Core.Data;
using Dapper;

namespace Complice.Core.Proof;

/// <summary>Reads a business's journal and the proof rows it records, and checks the chain (roadmap #93).</summary>
public sealed class ProofData(SqlConnectionFactory connections)
{
    public async Task<(IReadOnlyList<ActivityEntry> Entries, ChainHead? Head, ProofRows Rows)> LoadAsync(
        int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        using var results = await connection.QueryMultipleAsync(new CommandDefinition("tenant.Proof_Load",
            new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        var entries = (await results.ReadAsync<ActivityEntry>()).AsList();
        var head = await results.ReadSingleOrDefaultAsync<ChainHead>();
        var rows = new ProofRows(
            (await results.ReadAsync<AcknowledgmentRow>()).AsList(),
            (await results.ReadAsync<PaperSignatureRow>()).AsList(),
            (await results.ReadAsync<AdoptedPolicyRow>()).AsList(),
            (await results.ReadAsync<ContractRow>()).AsList(),
            (await results.ReadAsync<ContractInitialRow>()).AsList(),
            (await results.ReadAsync<ContractSignatureRow>()).AsList());
        return (entries, head, rows);
    }

    /// <summary>The reasons an erasure records (tenant.ActivityLog_EraseDetails).</summary>
    public static class ErasureReasons
    {
        /// <summary>A person asked to delete or anonymize what is about them (Law 25).</summary>
        public const string PersonRequest = "person_request";
        /// <summary>The details are no longer needed under a retention rule.</summary>
        public const string Retention = "retention";
    }

    /// <summary>
    /// Erases the details of the journal entries about or by one person (<paramref name="employeeId"/>) or about one
    /// subject, and records the erasure as its own chained entry, so the journal still checks out
    /// (docs/design/journal-erasure-2026-12-21.md). Returns the number of entries erased (0 writes nothing). Refuses
    /// (SQL error 50180) when one of those entries no longer matches its fingerprint: an erasure never hides a change.
    /// </summary>
    public async Task<int> EraseDetailsAsync(int tenantId, string reason, int? employeeId = null, string? subjectKind = null,
        int? subjectId = null, int? actorUserId = null, string? actorKind = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.ActivityLog_EraseDetails",
            new
            {
                TenantId = tenantId, Reason = reason, EmployeeId = employeeId, SubjectKind = subjectKind, SubjectId = subjectId,
                ActorUserId = actorUserId, ActorKind = actorKind,
            },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Checks the business's journal now (<see cref="ProofChain.Verify"/>).</summary>
    public async Task<ProofCheck> VerifyAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        var (entries, head, rows) = await LoadAsync(tenantId, cancellationToken);
        return ProofChain.Verify(entries, head, rows);
    }
}
