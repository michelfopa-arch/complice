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
}
