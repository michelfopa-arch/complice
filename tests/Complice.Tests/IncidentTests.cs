using Complice.Core.Data;
using Complice.Core.Privacy;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>What an entry of the confidentiality incident register shows (roadmap #32). No database.</summary>
public class IncidentStatusTests
{
    private static PrivacyIncident Incident(bool? serious, DateTime? cai = null, DateTime? people = null) => new()
    {
        PrivacyIncidentId = 1, Reference = "Lost laptop", DiscoveredOn = new DateTime(2026, 3, 10),
        Circumstances = "Left on a bus", InformationKinds = "Addresses", SeriousRisk = serious, CaiNotifiedOn = cai, PeopleNotifiedOn = people,
    };

    [Fact]
    public void A_serious_risk_needs_both_notices_and_an_unassessed_risk_is_flagged()
    {
        Assert.True(Incident(null).RiskToAssess);
        Assert.False(Incident(null).NotificationsMissing);
        Assert.True(Incident(true).NotificationsMissing);
        Assert.True(Incident(true, cai: new DateTime(2026, 3, 11)).NotificationsMissing);
        Assert.False(Incident(true, new DateTime(2026, 3, 11), new DateTime(2026, 3, 12)).NotificationsMissing);
        Assert.False(Incident(false).NotificationsMissing);
        Assert.False(Incident(false).RiskToAssess);
    }

    [Fact]
    public void An_entry_is_kept_five_years_after_the_business_learned_of_it()
    {
        Assert.Equal(new DateOnly(2031, 3, 10), Incident(false).KeepUntil);
    }
}

/// <summary>The register in the database, for a new Québec test business each time: owner only, free, dates checked.</summary>
public class IncidentDataTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly IncidentData _incidents = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<int> _users = [];
    private readonly List<int> _tenants = [];
    private int _ownerId;
    private int _managerId;
    private int _tenantId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        (_ownerId, _tenantId) = await BusinessAsync("owner");
        await using var connection = await Connections.OpenAsync();
        _managerId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email, TenantId, Role) OUTPUT inserted.UserId VALUES (@Email, @TenantId, 'manager')",
            new { Email = Email("manager"), TenantId = _tenantId });
        _users.Add(_managerId);
    }

    private async Task<(int UserId, int TenantId)> BusinessAsync(string name)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email(name) });
        _users.Add(userId);
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, "QC", $"Incident Test {name}", "fr", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail", ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
        _tenants.Add(tenantId);
        return (userId, tenantId);
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("UPDATE auth.AppUser SET TenantId = NULL WHERE UserId IN @Users", new { Users = _users });
        foreach (var tenantId in _tenants)
        {
            await connection.ExecuteAsync("""
                EXEC sp_set_session_context N'TenantId', @TenantId;
                DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                DELETE FROM tenant.PrivacyIncident WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                EXEC sp_set_session_context N'TenantId', NULL;
                """, new { TenantId = tenantId });
        }
        await connection.ExecuteAsync("DELETE FROM auth.AppUser WHERE UserId IN @Users", new { Users = _users });
    }

    private static PrivacyIncidentInput Input(string reference, DateOnly discovered, DateOnly? occurred = null, bool? serious = null,
        DateOnly? cai = null, DateOnly? people = null, string circumstances = "Laptop left on a bus", string kinds = "Names and addresses") =>
        new(reference, occurred, discovered, circumstances, kinds, 12, serious, cai, people, "Remote wipe");

    [Fact]
    public async Task The_owner_records_an_incident_updates_it_and_deletes_it()
    {
        var recorded = await _incidents.SaveAsync(_tenantId, _ownerId, null, Input(" Lost laptop ", Today.AddDays(-3), Today.AddDays(-4)));
        Assert.Equal(SaveIncidentStatus.Saved, recorded.Status);
        var id = recorded.PrivacyIncidentId!.Value;

        var listed = Assert.Single(await _incidents.ListAsync(_tenantId, _ownerId));
        Assert.Equal(("Lost laptop", 12, true), (listed.Reference, listed.PeopleCount, listed.RiskToAssess));

        var notified = Input("Lost laptop", Today.AddDays(-3), Today.AddDays(-4), true, Today.AddDays(-2), Today);
        Assert.Equal(SaveIncidentStatus.Saved, (await _incidents.SaveAsync(_tenantId, _ownerId, id, notified)).Status);
        var updated = Assert.Single(await _incidents.ListAsync(_tenantId, _ownerId));
        Assert.False(updated.NotificationsMissing);
        Assert.Equal("Remote wipe", updated.Measures);

        Assert.True(await _incidents.DeleteAsync(_tenantId, _ownerId, id));
        Assert.False(await _incidents.DeleteAsync(_tenantId, _ownerId, id));
        Assert.Empty(await _incidents.ListAsync(_tenantId, _ownerId));
    }

    /// <summary>The two items of the CAI's list that had no field: why the risk is serious or not, and public notices.</summary>
    [Fact]
    public async Task The_reasons_for_the_risk_and_the_public_notices_are_kept_and_exported()
    {
        var input = Input("Lost laptop", Today, serious: false) with { RiskReasons = " Encrypted disk, misuse unlikely ", PublicNotice = " None " };
        var id = (await _incidents.SaveAsync(_tenantId, _ownerId, null, input)).PrivacyIncidentId!.Value;
        var listed = Assert.Single(await _incidents.ListAsync(_tenantId, _ownerId));
        Assert.Equal(("Encrypted disk, misuse unlikely", "None"), (listed.RiskReasons, listed.PublicNotice));

        var changed = input with { SeriousRisk = true, RiskReasons = "Bank details", PublicNotice = "Website, to reach former customers" };
        Assert.Equal(SaveIncidentStatus.Saved, (await _incidents.SaveAsync(_tenantId, _ownerId, id, changed)).Status);
        listed = Assert.Single(await _incidents.ListAsync(_tenantId, _ownerId));
        Assert.Equal(("Bank details", "Website, to reach former customers"), (listed.RiskReasons, listed.PublicNotice));

        var export = (await new Complice.Core.Account.AccountData(Connections).ExportBusinessAsync(_tenantId)).Single(t => t.Name == "privacy-incidents");
        var row = Assert.Single(export.Rows);
        Assert.Equal("Bank details", row[export.Columns.ToList().IndexOf("RiskReasons")]);
        Assert.Equal("Website, to reach former customers", row[export.Columns.ToList().IndexOf("PublicNotice")]);
    }

    /// <summary>An entry from before the two fields: neither is required, nothing new is flagged, and it saves as it is.</summary>
    [Fact]
    public async Task An_entry_without_the_reasons_or_public_notices_still_lists_and_saves()
    {
        var old = Input("Old entry", Today.AddDays(-3), serious: true, cai: Today.AddDays(-2), people: Today.AddDays(-2));
        var id = (await _incidents.SaveAsync(_tenantId, _ownerId, null, old)).PrivacyIncidentId!.Value;
        Assert.Equal(SaveIncidentStatus.Saved, (await _incidents.SaveAsync(_tenantId, _ownerId, id, old with { RiskReasons = "", PublicNotice = "  " })).Status);

        var listed = Assert.Single(await _incidents.ListAsync(_tenantId, _ownerId));
        Assert.Null(listed.RiskReasons);
        Assert.Null(listed.PublicNotice);
        Assert.False(listed.NotificationsMissing || listed.RiskToAssess);
        Assert.Equal("Remote wipe", listed.Measures);
    }

    [Fact]
    public async Task A_manager_neither_sees_nor_changes_the_register()
    {
        var id = (await _incidents.SaveAsync(_tenantId, _ownerId, null, Input("A", Today))).PrivacyIncidentId!.Value;

        Assert.Empty(await _incidents.ListAsync(_tenantId, _managerId));
        Assert.Equal(SaveIncidentStatus.OwnerRequired, (await _incidents.SaveAsync(_tenantId, _managerId, null, Input("B", Today))).Status);
        Assert.Equal(SaveIncidentStatus.OwnerRequired, (await _incidents.SaveAsync(_tenantId, _managerId, id, Input("A", Today))).Status);
        Assert.False(await _incidents.DeleteAsync(_tenantId, _managerId, id));
        Assert.Single(await _incidents.ListAsync(_tenantId, _ownerId));
    }

    [Fact]
    public async Task Dates_follow_each_other_none_in_the_future_and_the_details_are_required()
    {
        async Task<SaveIncidentStatus> Save(PrivacyIncidentInput input) => (await _incidents.SaveAsync(_tenantId, _ownerId, null, input)).Status;

        Assert.Equal(SaveIncidentStatus.DatesInvalid, await Save(Input("A", Today.AddDays(1))));
        Assert.Equal(SaveIncidentStatus.DatesInvalid, await Save(Input("A", Today.AddDays(-2), occurred: Today.AddDays(-1))));
        Assert.Equal(SaveIncidentStatus.DatesInvalid, await Save(Input("A", Today.AddDays(-2), cai: Today.AddDays(-3))));
        Assert.Equal(SaveIncidentStatus.DatesInvalid, await Save(Input("A", Today.AddDays(-2), people: Today.AddDays(1))));
        Assert.Equal(SaveIncidentStatus.ReferenceRequired, await Save(Input("  ", Today)));
        Assert.Equal(SaveIncidentStatus.DetailsRequired, await Save(Input("A", Today, circumstances: " ")));
        Assert.Equal(SaveIncidentStatus.DetailsRequired, await Save(Input("A", Today, kinds: "")));
        Assert.Equal(SaveIncidentStatus.NotFound, (await _incidents.SaveAsync(_tenantId, _ownerId, int.MaxValue, Input("A", Today))).Status);
        Assert.Empty(await _incidents.ListAsync(_tenantId, _ownerId));
    }

    [Fact]
    public async Task The_register_stays_free_after_the_trial()
    {
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
        {
            await connection.ExecuteAsync("UPDATE tenant.Tenant SET CreatedUtc = DATEADD(DAY, -15, SYSUTCDATETIME()) WHERE TenantId = @TenantId",
                new { TenantId = _tenantId });
        }
        Assert.Equal(SaveIncidentStatus.Saved, (await _incidents.SaveAsync(_tenantId, _ownerId, null, Input("A", Today))).Status);
    }

    [Fact]
    public async Task One_business_never_sees_or_deletes_another_business_incidents()
    {
        var (otherOwner, otherTenant) = await BusinessAsync("other");
        var id = (await _incidents.SaveAsync(_tenantId, _ownerId, null, Input("Mine", Today))).PrivacyIncidentId!.Value;

        Assert.Empty(await _incidents.ListAsync(otherTenant, otherOwner));
        Assert.False(await _incidents.DeleteAsync(otherTenant, otherOwner, id));
        Assert.Equal(SaveIncidentStatus.NotFound, (await _incidents.SaveAsync(otherTenant, otherOwner, id, Input("Theirs", Today))).Status);
        Assert.Equal("Mine", Assert.Single(await _incidents.ListAsync(_tenantId, _ownerId)).Reference);
    }
}
