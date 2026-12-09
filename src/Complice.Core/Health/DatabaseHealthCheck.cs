using System.Data;
using Complice.Core.Data;
using Dapper;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Complice.Core.Health;

/// <summary>Healthy when the app can open the database and run ops.Health_Check.</summary>
public sealed class DatabaseHealthCheck(SqlConnectionFactory connections) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = await connections.OpenAsync(cancellationToken);
            var result = await connection.QuerySingleAsync<(string DatabaseName, int ActiveJurisdictionCount)>(new CommandDefinition(
                "ops.Health_Check", commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return HealthCheckResult.Healthy($"{result.DatabaseName}: {result.ActiveJurisdictionCount} active jurisdiction(s)");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database unreachable", ex);
        }
    }
}
