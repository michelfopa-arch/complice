using Complice.Core.Account;
using Complice.Core.Auth;
using Complice.Core.Billing;
using Complice.Core.Data;
using Complice.Core.Tenants;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Tests;

/// <summary>
/// Director decision 2026-12-13: no Stripe Checkout starts until the buyer accepts the purchase terms, and each
/// acceptance is recorded (billing.PurchaseAcceptance), kept per business and exported with its data.
/// </summary>
public class PurchaseAcceptanceTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private const string Version = "2026-12-13";
    private const int BlockPredicateError = 33504;
    private const int NotAllowedError = 50121;

    private readonly BillingData _billing = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _userA, _tenantA, _userB, _tenantB, _accountant, _practiceId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        (_userA, _tenantA) = await BusinessAsync("a");
        (_userB, _tenantB) = await BusinessAsync("b");
        await using var connection = await Connections.OpenAsync();
        _accountant = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email("cpa") });
        _practiceId = await new PracticeData(Connections).SaveAsync(_accountant, "Acceptance CPA");
    }

    private async Task<(int UserId, int TenantId)> BusinessAsync(string name)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email(name) });
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, "ON", $"Acceptance {name}", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
        return (userId, tenantId);
    }

    public async Task DisposeAsync()
    {
        await using (var operatorConnection = await Connections.OpenForOperatorAsync())
        {
            await operatorConnection.ExecuteAsync(
                "DELETE FROM billing.PurchaseAcceptance WHERE UserId IN @Users",
                new { Users = new[] { _userA, _userB, _accountant } });
        }
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("DELETE FROM auth.Practice WHERE PracticeId = @PracticeId", new { PracticeId = _practiceId });
        foreach (var tenantId in new[] { _tenantA, _tenantB }.Where(id => id > 0))
        {
            await using var tenant = await Connections.OpenAsync();
            await tenant.ExecuteAsync("""
                DELETE FROM auth.SigningToken WHERE TenantId = @TenantId;
                UPDATE auth.AppUser SET TenantId = NULL WHERE TenantId = @TenantId;
                EXEC sp_set_session_context N'TenantId', @TenantId;
                DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                DELETE FROM billing.Subscription WHERE TenantId = @TenantId;
                DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                """, new { TenantId = tenantId });
        }
        await connection.ExecuteAsync("DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox)", new { Pattern = $"%-{_suffix}@test.complice.local" });
        await connection.ExecuteAsync("DELETE FROM auth.AppUser WHERE UserId IN @Users", new { Users = new[] { _userA, _userB, _accountant } });
    }

    [Fact]
    public async Task Without_the_box_ticked_nothing_is_recorded_and_no_checkout_may_start()
    {
        Assert.False(await _billing.AcceptPurchaseTermsAsync(_tenantA, _userA, false, PurchaseKinds.Subscription, "essentials_month", Version, "en"));
        Assert.False(await _billing.AcceptPracticeTermsAsync(_practiceId, _accountant, false, "accountant_month", Version, "en"));
        Assert.Empty(await _billing.ListAcceptancesAsync(_tenantA));
    }

    [Fact]
    public async Task An_acceptance_is_recorded_with_the_person_the_terms_version_and_the_purchase_and_exported()
    {
        Assert.True(await _billing.AcceptPurchaseTermsAsync(_tenantA, _userA, true, PurchaseKinds.PolicyOnce, "harassment_policy", Version, "fr"));
        Assert.True(await _billing.AcceptPurchaseTermsAsync(_tenantA, _userA, true, PurchaseKinds.AllPoliciesOnce, null, Version, "en"));

        var list = await _billing.ListAcceptancesAsync(_tenantA);
        Assert.Equal(2, list.Count);
        var policy = Assert.Single(list, a => a.Kind == PurchaseKinds.PolicyOnce);
        Assert.Equal((_userA, Email("a"), "harassment_policy", Version, "fr"), (policy.UserId, policy.Email, policy.Item, policy.TermsVersion, policy.Culture));
        Assert.True(policy.AcceptedUtc > DateTime.UtcNow.AddMinutes(-5));

        var export = (await new AccountData(Connections).ExportBusinessAsync(_tenantA)).Single(t => t.Name == "purchase-acceptances");
        Assert.Equal(2, export.Rows.Count);
        Assert.Contains(export.Rows, r => (string?)r[export.Columns.ToList().IndexOf("Email")] == Email("a"));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _billing.AcceptPurchaseTermsAsync(_tenantA, _userA, true, "gift", null, Version, "en"));
    }

    [Fact]
    public async Task The_accountant_plan_is_recorded_for_the_practice_owner_only()
    {
        Assert.True(await _billing.AcceptPracticeTermsAsync(_practiceId, _accountant, true, "accountant_year", Version, "en"));
        var error = await Assert.ThrowsAsync<SqlException>(() =>
            _billing.AcceptPracticeTermsAsync(_practiceId, _userA, true, "accountant_year", Version, "en"));
        Assert.Equal(NotAllowedError, error.Number);

        await using var operatorConnection = await Connections.OpenForOperatorAsync();
        Assert.Equal(1, await operatorConnection.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM billing.PurchaseAcceptance WHERE PracticeId = @PracticeId AND TenantId IS NULL AND Kind = 'accountant_plan'",
            new { PracticeId = _practiceId }));
    }

    [Fact]
    public async Task A_business_neither_sees_nor_records_another_business_acceptances()
    {
        Assert.True(await _billing.AcceptPurchaseTermsAsync(_tenantB, _userB, true, PurchaseKinds.Subscription, "plus_year", Version, "en"));

        // A person of A cannot record an acceptance for B, even through the data class.
        var notMine = await Assert.ThrowsAsync<SqlException>(() =>
            _billing.AcceptPurchaseTermsAsync(_tenantB, _userA, true, PurchaseKinds.Subscription, "plus_year", Version, "en"));
        Assert.Equal(NotAllowedError, notMine.Number);

        // A connection for A naming B: Row-Level Security hides B's rows and blocks writing one.
        await using var connection = await Connections.OpenForTenantAsync(_tenantA);
        Assert.Empty(await connection.QueryAsync("billing.PurchaseAcceptance_List", new { TenantId = _tenantB }, commandType: System.Data.CommandType.StoredProcedure));
        var blocked = await Assert.ThrowsAsync<SqlException>(() => connection.ExecuteAsync("billing.PurchaseAcceptance_Record", new
        {
            TenantId = _tenantB, UserId = _userB, Kind = PurchaseKinds.Subscription, TermsVersion = Version, Culture = "en",
        }, commandType: System.Data.CommandType.StoredProcedure));
        Assert.Equal(BlockPredicateError, blocked.Number);

        Assert.Empty(await _billing.ListAcceptancesAsync(_tenantA));
        Assert.Equal(_userB, Assert.Single(await _billing.ListAcceptancesAsync(_tenantB)).UserId);
        Assert.Empty((await new AccountData(Connections).ExportBusinessAsync(_tenantA)).Single(t => t.Name == "purchase-acceptances").Rows);
    }
}
