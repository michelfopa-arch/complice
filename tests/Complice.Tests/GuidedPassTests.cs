using System.Xml.Linq;
using Complice.Core.Data;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Core.Text;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Roadmap #87, slice H: "Review and adopt, one after another". The pass opens the templates that may apply and are not
/// adopted, one at a time; it keeps no state (the queue is computed each time, skips and adoptions travel in the
/// address); and it never adopts or selects anything for the owner (roadmap #94).
/// </summary>
public class GuidedPassTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(LongDate.EasternTime(DateTime.UtcNow));

    private readonly PolicyData _policies = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<int> _users = [];
    private readonly List<int> _tenants = [];

    private static PolicySummary P(string code, bool required = true, bool adopted = false, bool covered = false, bool canAdopt = true, bool own = false) => new()
    {
        TemplateCode = code, TitleEn = code, TitleFr = code, IsRequired = required, AdoptedPolicyId = adopted ? 1 : null,
        CoveredByOwnPolicyId = covered ? 9 : null, CanAdopt = canAdopt, IsOwn = own,
    };

    [Fact]
    public void The_queue_is_what_may_apply_not_adopted_not_covered_and_adoptable_in_the_page_order()
    {
        var list = new[]
        {
            P("optional", required: false), P("a"), P("done", adopted: true), P("covered", covered: true),
            P("needs_plan", canAdopt: false), P("own_1", own: true), P("b"),
        };
        Assert.Equal(["a", "b"], GuidedPass.Queue(list).Select(p => p.TemplateCode));
        // The order is the policies page's (required first, then the page's own order).
        Assert.Equal(PolicyList.Ordered(list).Where(p => p.TemplateCode is "a" or "b").Select(p => p.TemplateCode),
            GuidedPass.Queue(list).Select(p => p.TemplateCode));
    }

    [Fact]
    public void Skipping_and_adopting_move_through_the_pass_without_any_stored_state()
    {
        var list = new List<PolicySummary> { P("a"), P("b"), P("c"), P("d") };
        var start = GuidedPass.Of(list, [], []);
        Assert.Equal("a", start.Next!.TemplateCode);
        Assert.Equal((1, 4), (start.Position, start.Total));

        var (skip, done) = start.AfterSkip("a");
        Assert.Equal(("a", (string?)null), (skip, done));
        var second = GuidedPass.Of(list, GuidedPass.Parse(skip), GuidedPass.Parse(done));
        Assert.Equal("b", second.Next!.TemplateCode);
        Assert.Equal((2, 4), (second.Position, second.Total));

        // The owner adopts "b" themself on its form; the list now says so.
        (skip, done) = second.AfterAdopt("b");
        Assert.Equal(("a", "b"), (skip, done));
        list[1] = P("b", adopted: true);
        var third = GuidedPass.Of(list, GuidedPass.Parse(skip), GuidedPass.Parse(done));
        Assert.Equal("c", third.Next!.TemplateCode);
        Assert.Equal((3, 4), (third.Position, third.Total));
        Assert.Equal(["b"], third.Adopted.Select(p => p.TemplateCode));
        Assert.Equal(["a"], third.Skipped.Select(p => p.TemplateCode));
        Assert.True(third.IsNext("c"));
        Assert.False(third.IsNext("a"));
    }

    [Fact]
    public void A_code_in_the_address_proves_nothing()
    {
        // "done" lists only what is adopted now; a skipped code adopted since is no longer "skipped".
        var list = new[] { P("a"), P("b", adopted: true), P("c") };
        var pass = GuidedPass.Of(list, ["b", "zz"], ["a", "zz"]);
        Assert.Empty(pass.Adopted);
        Assert.Empty(pass.Skipped);
        Assert.Equal(["c"], pass.Remaining.Select(p => p.TemplateCode));   // "a" was claimed done: not opened again in this pass

        Assert.Equal(["ok_1", "b2"], GuidedPass.Parse(" ok_1,,B,b2,ok_1,<x>,a-b "));
        Assert.Empty(GuidedPass.Parse(null));
        Assert.Equal(GuidedPass.MaxCodes, GuidedPass.Parse(string.Join(",", Enumerable.Range(0, 100).Select(i => $"c{i}"))).Count);
        Assert.Null(GuidedPass.Join([]));
    }

    [Fact]
    public void The_pass_never_adopts_and_has_no_adopt_all()
    {
        var root = Root();
        var page = File.ReadAllText(Path.Combine(root, "src", "Complice.Web", "Pages", "App", "PolicyPass.cshtml"));
        var model = File.ReadAllText(Path.Combine(root, "src", "Complice.Web", "Pages", "App", "PolicyPass.cshtml.cs"));
        Assert.DoesNotContain("method=\"post\"", page);
        Assert.DoesNotContain("AdoptAsync", model);
        Assert.DoesNotContain("OnPost", model);

        var english = Texts(root, "SharedResource.resx");
        var french = Texts(root, "SharedResource.fr.resx");
        var keys = english.Keys.Where(k => k.StartsWith("Pass", StringComparison.Ordinal) && !k.StartsWith("Passw", StringComparison.Ordinal)).ToList();
        Assert.True(keys.Count >= 20);
        foreach (var key in keys)
        {
            Assert.True(french.ContainsKey(key), $"no French text for {key}");
            foreach (var text in new[] { english[key], french[key] })
            {
                Assert.DoesNotMatch("(?i)adopt all|adopter toutes|tout adopter|required|obligatoire|compliant|conforme", text);
                Assert.DoesNotContain("·", text);
            }
            Assert.DoesNotMatch(@"[^\u00a0]:", french[key].Replace("{0}", ""));
        }
        Assert.Equal("Policy {0} of {1}", english["PassStep"]);
        Assert.Equal("Politique {0} sur {1}", french["PassStep"]);
    }

    [Fact]
    public async Task Adopting_in_the_pass_is_recorded_as_guided_and_stays_in_its_business_and_province()
    {
        var (userId, tenantId) = await BusinessAsync("on", "ON");
        var (_, otherTenantId) = await BusinessAsync("qc", "QC");

        var list = await _policies.ListAsync(tenantId);
        var queue = GuidedPass.Queue(list);
        Assert.True(queue.Count >= 2, $"the pass opens {queue.Count} templates for a 25-49 Ontario business");
        var first = queue[0];

        var template = (await _policies.GetVersionAsync("ON", first.TemplateCode))!;
        var result = await _policies.AdoptAsync(tenantId, userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => "Answer"), Today, timing: new AdoptTiming(DateTime.UtcNow.AddMinutes(-2), AdoptTiming.Guided));
        Assert.Equal(AdoptStatus.Adopted, result.Status);
        await using (var connection = await Connections.OpenForTenantAsync(tenantId))
            Assert.Equal("guided", await connection.QuerySingleAsync<string>(
                "SELECT AdoptedVia FROM tenant.AdoptedPolicy WHERE AdoptedPolicyId = @Id", new { Id = result.AdoptedPolicyId }));

        var pass = GuidedPass.Of(await _policies.ListAsync(tenantId), [], [first.TemplateCode]);
        Assert.Equal([first.TemplateCode], pass.Adopted.Select(p => p.TemplateCode));
        Assert.DoesNotContain(pass.Remaining, p => p.TemplateCode == first.TemplateCode);
        Assert.Equal(queue.Count, pass.Total);

        // Nothing else was adopted by the pass: only the one the owner adopted.
        Assert.Single(await _policies.ListAsync(tenantId), p => p.AdoptedPolicyId is not null);

        // The Québec business: its own province's templates only, and the Ontario adoption means nothing there.
        var quebec = await _policies.ListAsync(otherTenantId);
        var quebecPass = GuidedPass.Of(quebec, [], [first.TemplateCode]);
        Assert.Empty(quebecPass.Adopted);
        var ontarioCodes = list.Select(p => p.TemplateCode).ToHashSet();
        var quebecOnly = quebec.Select(p => p.TemplateCode).Where(c => !ontarioCodes.Contains(c)).ToList();
        Assert.All(quebecPass.Remaining, p => Assert.Contains(p.TemplateCode, quebec.Select(q => q.TemplateCode)));
        Assert.NotEmpty(quebecOnly);
    }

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

    private async Task<(int UserId, int TenantId)> BusinessAsync(string name, string province)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = $"pass-{name}-{_suffix}@test.complice.local" });
        _users.Add(userId);
        var answers = province == "QC" ? new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n25_49", ["sector"] = "retail", ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "no",
        } : new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n25_49", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        };
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, province, $"Pass Test {name} inc.", "en", answers)).User!.TenantId!.Value;
        _tenants.Add(tenantId);
        return (userId, tenantId);
    }

    private static Dictionary<string, string> Texts(string root, string file) =>
        XDocument.Load(Path.Combine(root, "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }
}
