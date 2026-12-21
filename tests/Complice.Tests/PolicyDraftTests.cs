using Complice.Core.Data;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Core.Text;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Roadmap #87, slice E: what the owner typed in a policy's form comes back until it is adopted; adopting, "Start over"
/// and closing the business delete it; another business never reads it.
/// </summary>
public class PolicyDraftTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(LongDate.EasternTime(DateTime.UtcNow));

    private readonly PolicyData _policies = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<int> _users = [];
    private readonly List<int> _tenants = [];

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        foreach (var tenantId in _tenants)
        {
            await using var connection = await Connections.OpenForTenantAsync(tenantId);
            await connection.ExecuteAsync("""
                IF NOT EXISTS (SELECT 1 FROM ops.TenantClosure WHERE TenantId = @TenantId)
                    INSERT ops.TenantClosure (TenantId, TenantPublicId, PurgeAfterUtc) VALUES (@TenantId, NEWID(), DATEADD(DAY, -1, SYSUTCDATETIME()));
                EXEC tenant.Tenant_Purge @TenantId = @TenantId;
                """, new { TenantId = tenantId });
        }
        await using var plain = await Connections.OpenAsync();
        await plain.ExecuteAsync("""
            DELETE FROM ops.TenantClosure WHERE TenantId IN @Tenants;
            DELETE FROM auth.AppUser WHERE UserId IN @Users;
            """, new { Tenants = _tenants, Users = _users });
    }

    private async Task<(int UserId, int TenantId)> BusinessAsync(string name)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = $"{name}-{_suffix}@test.complice.local" });
        _users.Add(userId);
        var answers = new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        };
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, "ON", $"Draft Test {name} inc.", "en", answers)).User!.TenantId!.Value;
        _tenants.Add(tenantId);
        return (userId, tenantId);
    }

    [Fact]
    public async Task A_draft_comes_back_until_the_policy_is_adopted()
    {
        var (userId, tenantId) = await BusinessAsync("owner");
        Assert.Null(await _policies.GetDraftAsync(tenantId, "harassment_policy"));

        await _policies.SaveDraftAsync(tenantId, userId, "harassment_policy",
            new Dictionary<string, string?> { ["report_to_name"] = "Rita Lee", ["report_to_phone"] = "", ["unknown_box"] = null }, Today);
        var draft = await _policies.GetDraftAsync(tenantId, "harassment_policy");
        Assert.NotNull(draft);
        Assert.Equal(new Dictionary<string, string?> { ["report_to_name"] = "Rita Lee" }, draft.Values);   // empty answers are not kept
        Assert.Equal(Today, draft.AdoptedOn);

        // Saving again replaces the draft: one per business and policy.
        await _policies.SaveDraftAsync(tenantId, userId, "harassment_policy", new Dictionary<string, string?> { ["report_to_name"] = "Sam Roy" }, null);
        draft = await _policies.GetDraftAsync(tenantId, "harassment_policy");
        Assert.Equal("Sam Roy", draft!.Values["report_to_name"]);
        Assert.Null(draft.AdoptedOn);

        // A template the province does not have is not saved.
        await _policies.SaveDraftAsync(tenantId, userId, "no_such_template", new Dictionary<string, string?> { ["a"] = "b" }, null);
        Assert.Null(await _policies.GetDraftAsync(tenantId, "no_such_template"));

        // Adopting the policy deletes its draft.
        var template = (await _policies.GetVersionAsync("ON", "harassment_policy"))!;
        var adopted = await _policies.AdoptAsync(tenantId, userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => "Answer"), Today);
        Assert.NotNull(adopted.AdoptedPolicyId);
        Assert.Null(await _policies.GetDraftAsync(tenantId, "harassment_policy"));
    }

    [Fact]
    public async Task Start_over_removes_the_draft_and_another_business_never_reads_it()
    {
        var (userId, tenantId) = await BusinessAsync("first");
        var (otherUserId, otherTenantId) = await BusinessAsync("second");
        await _policies.SaveDraftAsync(tenantId, userId, "workplace_violence_policy", new Dictionary<string, string?> { ["report_to_name"] = "Rita Lee" }, null);

        // Row-level security: the other business's session sees no draft of this one, and cannot write one for it.
        await using (var other = await Connections.OpenForTenantAsync(otherTenantId))
        {
            Assert.Equal(0, await other.QuerySingleAsync<int>("SELECT COUNT(*) FROM tenant.PolicyDraft WHERE TenantId = @TenantId", new { TenantId = tenantId }));
            await Assert.ThrowsAnyAsync<Exception>(() => other.ExecuteAsync(
                "INSERT INTO tenant.PolicyDraft (TenantId, TemplateCode, ValuesJson, UpdatedByUserId) VALUES (@TenantId, 'harassment_policy', N'{}', @UserId)",
                new { TenantId = tenantId, UserId = otherUserId }));
        }

        await _policies.RemoveDraftAsync(tenantId, "workplace_violence_policy");
        Assert.Null(await _policies.GetDraftAsync(tenantId, "workplace_violence_policy"));
    }

    [Fact]
    public async Task Closing_the_business_deletes_its_drafts_and_the_export_lists_them()
    {
        var (userId, tenantId) = await BusinessAsync("closing");
        await _policies.SaveDraftAsync(tenantId, userId, "harassment_policy", new Dictionary<string, string?> { ["report_to_name"] = "Rita Lee" }, null);

        var export = await new Complice.Core.Account.AccountData(Connections).ExportBusinessAsync(tenantId);
        var drafts = Assert.Single(export, t => t.Name == "policy-drafts");
        Assert.Single(drafts.Rows);

        await using var connection = await Connections.OpenForTenantAsync(tenantId);
        await connection.ExecuteAsync("""
            INSERT ops.TenantClosure (TenantId, TenantPublicId, PurgeAfterUtc) VALUES (@TenantId, NEWID(), DATEADD(DAY, -1, SYSUTCDATETIME()));
            EXEC tenant.Tenant_Purge @TenantId = @TenantId;
            """, new { TenantId = tenantId });
        await using var plain = await Connections.OpenAsync();
        Assert.Equal(0, await plain.QuerySingleAsync<int>("SELECT COUNT(*) FROM tenant.PolicyDraft WHERE TenantId = @TenantId", new { TenantId = tenantId }));
    }
}
