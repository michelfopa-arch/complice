using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Complice.Core.Data;

/// <summary>
/// Opens SQL connections. For a signed-in user, names the tenant in the session so that
/// Row-Level Security only shows that tenant's rows (AD-4).
/// </summary>
public sealed class SqlConnectionFactory
{
    public const string ConnectionStringName = "Complice";

    private readonly string _connectionString;

    public SqlConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is missing. See appsettings.Development.json.");
    }

    public SqlConnectionFactory(string connectionString) => _connectionString = connectionString;

    /// <summary>Opens a connection with no tenant: for reference data, sign-in and public pages.</summary>
    public async Task<SqlConnection> OpenAsync(CancellationToken cancellationToken = default)
    {
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    /// <summary>
    /// Opens a connection that sees every tenant (AD-23). Only the admin page uses it, after checking that the signed-in
    /// person is the operator; nothing else may call it.
    /// </summary>
    public async Task<SqlConnection> OpenForOperatorAsync(CancellationToken cancellationToken = default)
    {
        var connection = await OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            "sys.sp_set_session_context",
            new { key = "Operator", value = 1, read_only = 1 },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return connection;
    }

    /// <summary>Opens a connection for one tenant. The tenant cannot be changed on this connection.</summary>
    public async Task<SqlConnection> OpenForTenantAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        var connection = await OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            "sys.sp_set_session_context",
            new { key = "TenantId", value = tenantId, read_only = 1 },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return connection;
    }
}
