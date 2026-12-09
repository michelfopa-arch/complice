using System.Data;
using Complice.Core.Data;
using Dapper;

namespace Complice.Core.Rules;

public sealed record Jurisdiction(string JurisdictionCode, string NameEn, string NameFr, bool IsActive)
{
    public string Name(string culture) => culture == "fr" ? NameFr : NameEn;
}

/// <summary>Calls the [rules] jurisdiction procedures (AD-3: procedures only).</summary>
public sealed class JurisdictionData(SqlConnectionFactory connections)
{
    public async Task<IReadOnlyList<Jurisdiction>> ListAsync(bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<Jurisdiction>(new CommandDefinition(
            "rules.Jurisdiction_List",
            new { ActiveOnly = activeOnly },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return rows.AsList();
    }
}
