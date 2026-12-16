using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>The first-run checklist (roadmap #16), walked through by a new test business.</summary>
public class ChecklistTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly ChecklistData _checklists = new(Connections);
    private readonly EmployeeData _employees = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _userId;
    private int _tenantId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email("owner") });
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, "ON", "Checklist Test", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            DELETE FROM auth.SigningToken WHERE TenantId = @TenantId;
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.Employee WHERE TenantId = @TenantId;
            DELETE FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId;
            DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId, Pattern = $"%-{_suffix}@test.complice.local" });
    }

    private async Task<Checklist> GetAsync() => (await _checklists.GetAsync(_tenantId))!;

    private static string Done(Checklist c) => string.Concat(c.Steps.Select(s => s.Done ? "x" : "."));

    [Fact]
    public async Task Steps_tick_off_as_the_business_sets_up_and_the_list_goes_away_when_done()
    {
        var start = await GetAsync();
        Assert.Equal(("x...", "adopt", true, null), (Done(start), start.NextStep, start.IsVisible, start.FirstTemplateCode));

        var template = (await _policies.GetVersionAsync("ON", "harassment_policy"))!;
        var adoptedId = (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => "x"), Today)).AdoptedPolicyId!.Value;
        var adopted = await GetAsync();
        Assert.Equal(("xx..", "employees", "harassment_policy"), (Done(adopted), adopted.NextStep, adopted.FirstTemplateCode));

        var employeeId = (await _employees.SaveAsync(_tenantId, null, "Ana", Email("ana"), "Clerk", "fr")).EmployeeId!.Value;
        Assert.Equal(("xxx.", "sign"), (Done(await GetAsync()), (await GetAsync()).NextStep));

        await _employees.RequestSignaturesAsync(_tenantId, _userId, adoptedId,
            [new SignatureRequest(employeeId, LoginCodes.GenerateLinkToken(), "Sign", "<p>link</p>", "link")]);
        var done = await GetAsync();
        Assert.Equal(("xxxx", null, true, false), (Done(done), done.NextStep, done.IsComplete, done.IsVisible));
    }

    [Fact]
    public async Task Archived_employees_do_not_count_and_hiding_is_for_the_whole_business()
    {
        var id = (await _employees.SaveAsync(_tenantId, null, "Ben", null, null, "en")).EmployeeId!.Value;
        await _employees.SetArchivedAsync(_tenantId, id, true);
        Assert.Equal(0, (await GetAsync()).Employees);

        await _checklists.HideAsync(_tenantId);
        await _checklists.HideAsync(_tenantId);
        var hidden = await GetAsync();
        Assert.NotNull(hidden.ChecklistHiddenUtc);
        Assert.False(hidden.IsVisible);
    }
}
