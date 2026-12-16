using Complice.Core.Data;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Quality loop, round 3 (docs/qa/qa-report-loop-round3-2026-12-16.md): the bugs found by the bug hunter, against the
/// local database, for a new test business each time.
/// </summary>
public class QaLoopRound3DatabaseTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly PolicyData _policies = new(Connections);
    private readonly string _email = $"test-{Guid.NewGuid():N}@test.complice.local";
    private int _userId;
    private int _tenantId;

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = _email });
        var created = await new BusinessData(Connections).CreateAsync(_userId, "QC", "Round Three Test", "fr", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail", ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "no",
        });
        _tenantId = created.User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId;
            DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId });
    }

    private static Dictionary<string, string> Filled(TemplateVersion template) =>
        template.Fields.ToDictionary(f => f.FieldCode, f => $"Valeur {f.FieldCode}");

    private async Task<int> AdoptionsAsync()
    {
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        return await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId", new { TenantId = _tenantId });
    }

    private async Task<int> JournalEntriesAsync()
    {
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        return await connection.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM tenant.ActivityLog WHERE TenantId = @TenantId AND SubjectKind = 'adopted_policy'", new { TenantId = _tenantId });
    }

    /// <summary>LR3-01 (round 2 leftover): a double click on Adopt, or the same form sent twice, made two identical
    /// adoptions, two journal entries and two usage counts. The second one now returns the first one's id and adds
    /// nothing, even when both run at the same time; a change, or the same form shown again later, still adopts.</summary>
    [Fact]
    public async Task LR3_01_adopting_twice_from_the_same_form_keeps_one_adoption()
    {
        var template = (await _policies.GetVersionAsync("QC", "harassment_policy"))!;
        var values = Filled(template);
        var opened = new AdoptTiming(DateTime.UtcNow.AddMinutes(-2));

        // A double click: both requests at once.
        var both = await Task.WhenAll(
            _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today, null, default, opened),
            _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today, null, default, opened));
        Assert.All(both, r => Assert.Equal(AdoptStatus.Adopted, r.Status));
        Assert.Equal(both[0].AdoptedPolicyId, both[1].AdoptedPolicyId);
        // The same form sent again a little later (back button, second tab), or without the time the form was shown.
        var again = await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today, null, default, opened);
        var noTiming = await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today);
        Assert.Equal(both[0].AdoptedPolicyId, again.AdoptedPolicyId);
        Assert.Equal(both[0].AdoptedPolicyId, noTiming.AdoptedPolicyId);
        Assert.Equal(1, await AdoptionsAsync());
        Assert.Equal(1, await JournalEntriesAsync());

        // A changed answer is a new adoption.
        var changed = new Dictionary<string, string>(values) { [template.Fields[0].FieldCode] = "Autre valeur" };
        var second = await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, changed, Today, null, default, opened);
        Assert.NotEqual(both[0].AdoptedPolicyId, second.AdoptedPolicyId);
        // Going back to the first answers is one too: it is no longer the latest adoption.
        var back = await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today, null, default, opened);
        Assert.NotEqual(both[0].AdoptedPolicyId, back.AdoptedPolicyId);
        Assert.NotEqual(second.AdoptedPolicyId, back.AdoptedPolicyId);
        // The same answers from a form shown after the latest adoption: the owner adopts again on purpose.
        await Task.Delay(TimeSpan.FromSeconds(3));
        var reopened = await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today, null, default,
            new AdoptTiming(DateTime.UtcNow.AddSeconds(-1)));
        Assert.NotEqual(back.AdoptedPolicyId, reopened.AdoptedPolicyId);
        Assert.Equal(4, await AdoptionsAsync());
        Assert.Equal(4, await JournalEntriesAsync());
    }
}
