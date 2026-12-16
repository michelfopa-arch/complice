using System.Text.RegularExpressions;

namespace Complice.Tests;

/// <summary>
/// Quality loop, round 1 (docs/qa/qa-report-loop-round1-2026-12-16.md): the bugs found by the bug hunter that live in
/// the pages and scripts. The database ones are in DatabaseTests.
/// </summary>
public class QaLoopRound1Tests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static string Web(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    private static IEnumerable<(string Name, string Text)> Pages() =>
        Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Web", "Pages"), "*.cshtml", SearchOption.AllDirectories)
            .Select(p => (Path.GetFileName(p), File.ReadAllText(p)));

    /// <summary>LR1-01: a file over its limit is refused in the page, before it is sent: every file field says its
    /// limit and its message, and the script stops the form.</summary>
    [Fact]
    public void LR1_01_every_file_field_has_its_limit_and_its_message()
    {
        var fields = Pages().SelectMany(p => Regex.Matches(p.Text, "<input[^>]*type=\"file\"[^>]*>").Select(m => (p.Name, Tag: m.Value))).ToList();
        Assert.True(fields.Count >= 8, $"{fields.Count} file fields");
        foreach (var (name, tag) in fields)
        {
            Assert.Matches("data-max-bytes=\"@[^\"]*MaxBytes\"", tag);
            Assert.Matches("data-too-large=\"@T\\[", tag);
            Assert.True(tag.Contains("data-max-bytes"), name);
        }
        var script = Web("wwwroot", "js", "page.js");
        Assert.Contains("input[type=file][data-max-bytes]", script);
        Assert.Contains("event.preventDefault()", script);
    }

    /// <summary>LR1-02: the signing page of a closed business says so and offers nothing; "Ask for a new link" crashed.</summary>
    [Fact]
    public void LR1_02_the_signing_page_of_a_closed_business_offers_nothing()
    {
        var model = Web("Pages", "Sign.cshtml.cs");
        Assert.Contains("CanRenew => Link is { LinkStatus: \"expired\", BusinessClosed: false }", model);
        Assert.Contains("CanContinue => Link is { IsPerPerson: false, IsPastExpiry: false, BusinessClosed: false }", model);
        Assert.Contains("if (Link is null || Link.BusinessClosed) return;", model);
        Assert.Contains("if (Link is not { LinkStatus: \"expired\", BusinessClosed: false } link", model);
        var view = Web("Pages", "Sign.cshtml");
        Assert.Contains("@if (link is { BusinessClosed: true })", view);
        Assert.Contains("Model.ShowRightsStep || link is { BusinessClosed: true })", view);
    }
}

/// <summary>LR1-02 in the database: a closed business's signing link reads as closed.</summary>
public class QaLoopRound1DataTests : IAsyncLifetime
{
    private static readonly Complice.Core.Data.SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly Complice.Core.Employees.EmployeeData _employees = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _ownerId;
    private int _tenantId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _ownerId = await Dapper.SqlMapper.QuerySingleAsync<int>(connection,
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email("owner") });
        _tenantId = (await new Complice.Core.Tenants.BusinessData(Connections).CreateAsync(_ownerId, "ON", "Fermeture Test inc.", "fr", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await Dapper.SqlMapper.ExecuteAsync(connection, """
            IF EXISTS (SELECT 1 FROM ops.TenantClosure WHERE TenantId = @TenantId)
                UPDATE ops.TenantClosure SET PurgeAfterUtc = DATEADD(DAY, -1, SYSUTCDATETIME()) WHERE TenantId = @TenantId;
            ELSE
                INSERT ops.TenantClosure (TenantId, TenantPublicId, PurgeAfterUtc) VALUES (@TenantId, NEWID(), DATEADD(DAY, -1, SYSUTCDATETIME()));
            EXEC sp_set_session_context N'TenantId', @TenantId;
            EXEC tenant.Tenant_Purge @TenantId = @TenantId;
            EXEC sp_set_session_context N'TenantId', NULL;
            DELETE FROM ops.TenantClosure WHERE TenantId = @TenantId;
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { TenantId = _tenantId, UserId = _ownerId, Pattern = $"%-{_suffix}@test.complice.local" });
    }

    [Fact]
    public async Task LR1_02_a_closed_business_signing_link_reads_as_closed()
    {
        var policies = new Complice.Core.Policies.PolicyData(Connections);
        var template = (await policies.GetVersionAsync("ON", "harassment_policy"))!;
        Assert.NotNull((await policies.AdoptAsync(_tenantId, _ownerId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => "x"), new DateOnly(2026, 12, 1))).AdoptedPolicyId);
        var employeeId = (await _employees.SaveAsync(_tenantId, null, "Léa Côté", Email("lea"), null, "fr", new DateOnly(2020, 1, 6))).EmployeeId!.Value;
        var token = Complice.Core.Auth.LoginCodes.GenerateLinkToken();
        Assert.Equal(Complice.Core.Employees.SignatureActionStatus.Done,
            (await _employees.CreateSigningLinkAsync(_tenantId, _ownerId, null, employeeId, token)).Status);
        Assert.False((await _employees.GetSigningBundleAsync(token))!.BusinessClosed);

        Assert.Equal(Complice.Core.Account.CloseBusinessStatus.Closed,
            await new Complice.Core.Account.AccountData(Connections).CloseBusinessAsync(_tenantId, _ownerId, "Fermeture Test inc."));
        var closed = (await _employees.GetSigningBundleAsync(token))!;
        Assert.True(closed.BusinessClosed);
    }
}
