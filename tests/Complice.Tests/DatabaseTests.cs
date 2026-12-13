using Complice.Core.Data;
using Complice.Core.Rules;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Runs against the local database published by scripts/db-publish.ps1 (with test data).
/// Same connection string as the web app on every laptop (AD-13). Set COMPLICE_TEST_DB to use another one.
/// </summary>
public class DatabaseTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    [Fact]
    public async Task Jurisdiction_List_returns_Ontario_and_Quebec_as_active()
    {
        var all = await new JurisdictionData(Connections).ListAsync(activeOnly: true);
        Assert.Contains(all, j => j.JurisdictionCode == "ON" && j.IsActive);
        Assert.Contains(all, j => j.JurisdictionCode == "QC" && j.IsActive);   // open since roadmap #28
    }

    [Fact]
    public async Task Row_level_security_hides_tenants_without_a_tenant_context()
    {
        await using var connection = await Connections.OpenAsync();
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tenant.Tenant"));
    }

    [Fact]
    public async Task Row_level_security_shows_only_the_named_tenant()
    {
        await using var connection = await Connections.OpenForTenantAsync(1);
        var tenantIds = (await connection.QueryAsync<int>("SELECT TenantId FROM tenant.Tenant")).AsList();
        Assert.Equal([1], tenantIds);
    }

    [Fact]
    public async Task A_read_does_not_wait_for_another_business_uncommitted_change()
    {
        // Without READ_COMMITTED_SNAPSHOT (on by default in Azure SQL Database, set by the database project), a scan
        // waits on every locked row it passes, also rows Row-Level Security then hides: two businesses' sessions could
        // deadlock (error 1205), which made the test suite fail now and then.
        await using var plain = await Connections.OpenAsync();
        Assert.True(await plain.ExecuteScalarAsync<bool>(
            "SELECT is_read_committed_snapshot_on FROM sys.databases WHERE database_id = DB_ID()"));

        await using var writer = await Connections.OpenForTenantAsync(1);
        await using var transaction = await writer.BeginTransactionAsync();
        await writer.ExecuteAsync("INSERT INTO tenant.Employee (TenantId, FullName) VALUES (1, N'Uncommitted')", transaction: transaction);

        await using var reader = await Connections.OpenForTenantAsync(2);
        Assert.Equal(0, await reader.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM tenant.Employee WITH (INDEX(1))", commandTimeout: 5));
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task A_pooled_connection_does_not_keep_the_previous_tenant()
    {
        // A pool of one connection: the second open reuses the same physical session as the first, so a tenant left
        // in SESSION_CONTEXT would show here. The pool resets the session (sp_reset_connection) before reuse.
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
            ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True")
        {
            MaxPoolSize = 1, ApplicationName = "Complice.Tests pooled-context " + Guid.NewGuid().ToString("N"),
        };
        var pooled = new SqlConnectionFactory(builder.ConnectionString);

        int firstSpid;
        await using (var tenant = await pooled.OpenForTenantAsync(1))
        {
            firstSpid = await tenant.ExecuteScalarAsync<int>("SELECT @@SPID");
            Assert.Equal(1, await tenant.ExecuteScalarAsync<int>("SELECT CAST(SESSION_CONTEXT(N'TenantId') AS INT)"));
        }

        await using (var plain = await pooled.OpenAsync())
        {
            Assert.Equal(firstSpid, await plain.ExecuteScalarAsync<int>("SELECT @@SPID"));
            Assert.Null(await plain.ExecuteScalarAsync<int?>("SELECT CAST(SESSION_CONTEXT(N'TenantId') AS INT)"));
            Assert.Equal(0, await plain.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tenant.Tenant"));
        }

        // The read-only key of the earlier use does not stop the next one from naming its own tenant.
        await using var other = await pooled.OpenForTenantAsync(2);
        Assert.Equal(firstSpid, await other.ExecuteScalarAsync<int>("SELECT @@SPID"));
        Assert.Equal(2, await other.ExecuteScalarAsync<int>("SELECT CAST(SESSION_CONTEXT(N'TenantId') AS INT)"));
        Microsoft.Data.SqlClient.SqlConnection.ClearPool(other);
    }
}
