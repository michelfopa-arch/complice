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

    /// <summary>Checks the business's journal now (<see cref="ProofChain.Verify"/>).</summary>
    public async Task<ProofCheck> VerifyAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        var (entries, head, rows) = await LoadAsync(tenantId, cancellationToken);
        return ProofChain.Verify(entries, head, rows);
    }
}
