using System.Xml.Linq;
using Complice.Core.Data;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Core.Text;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Quality round 8 (docs/qa/quality-loop.md, "8 (Director)"): removing an own policy that was the reason its obligation
/// shows as done (tenant.OwnPolicy_Remove) adds a "not done" row, so the obligation is back to do, unless our template
/// or another own policy still covers it, or the owner marked it done by hand since. Its notes ("Own policy: ...",
/// "Own policy removed: ...") show in the page's language, and the user guide explains the covered card. Both provinces.
/// </summary>
public class QualityRound8OwnPolicyRemoveTests : IAsyncLifetime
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

    private async Task<(int UserId, int TenantId)> BusinessAsync(string jurisdiction)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = $"owner{_users.Count}-{_suffix}@test.complice.local" });
        _users.Add(userId);
        var answers = jurisdiction == "QC"
            ? new Dictionary<string, string> { ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail", ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "no" }
            : new Dictionary<string, string>
            {
                ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
                ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
            };
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, jurisdiction, "Round Eight Test", jurisdiction == "QC" ? "fr" : "en", answers)).User!.TenantId!.Value;
        _tenants.Add(tenantId);
        return (userId, tenantId);
    }

    private static OwnPolicyInput Own(string? obligationCode, string title = "Our respect at work policy") =>
        new(title, "Notre politique de respect au travail", "We do not accept harassment.", "Nous n'acceptons pas le harcèlement.", obligationCode, Today);

    private sealed record Evidence(int ObligationId, bool IsDone, string? Note);

    /// <summary>The obligation's latest evidence row (its status), or null when nothing was recorded.</summary>
    private static async Task<Evidence?> LatestAsync(int tenantId, string obligationCode)
    {
        await using var connection = await Connections.OpenForTenantAsync(tenantId);
        return await connection.QuerySingleOrDefaultAsync<Evidence>("""
            SELECT TOP (1) e.ObligationId, e.IsDone, e.Note
            FROM tenant.ObligationEvidence e JOIN rules.Obligation o ON o.ObligationId = e.ObligationId
            WHERE e.TenantId = @TenantId AND o.ObligationCode = @Code
            ORDER BY e.EvidenceId DESC
            """, new { TenantId = tenantId, Code = obligationCode });
    }

    private static async Task<int> EvidenceCountAsync(int tenantId)
    {
        await using var connection = await Connections.OpenForTenantAsync(tenantId);
        return await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM tenant.ObligationEvidence WHERE TenantId = @TenantId", new { TenantId = tenantId });
    }

    [Theory]
    [InlineData("ON", "harassment_policy")]
    [InlineData("ON", "ohs_policy")]
    [InlineData("QC", "harassment_policy")]
    public async Task Removing_the_own_policy_puts_its_obligation_back_to_do(string jurisdiction, string code)
    {
        var (userId, tenantId) = await BusinessAsync(jurisdiction);
        var saved = await _policies.SaveOwnAsync(tenantId, userId, null, Own(code));
        var done = await LatestAsync(tenantId, code);
        Assert.True(done!.IsDone);
        Assert.StartsWith(AdoptionNote.OwnPolicyPrefix, done.Note);

        Assert.True(await _policies.RemoveOwnAsync(tenantId, userId, saved.OwnPolicyId!.Value));

        var after = await LatestAsync(tenantId, code);
        Assert.False(after!.IsDone);
        Assert.Equal(done.ObligationId, after.ObligationId);
        var title = jurisdiction == "QC" ? "Notre politique de respect au travail" : "Our respect at work policy";
        Assert.Equal(AdoptionNote.OwnPolicyRemovedPrefix + title, after.Note);
        Assert.Equal(title, AdoptionNote.RemovedOwnPolicyTitle(after.Note));

        // Removing again changes nothing.
        var count = await EvidenceCountAsync(tenantId);
        Assert.False(await _policies.RemoveOwnAsync(tenantId, userId, saved.OwnPolicyId.Value));
        Assert.Equal(count, await EvidenceCountAsync(tenantId));
    }

    [Theory]
    [InlineData("ON")]
    [InlineData("QC")]
    public async Task Another_own_policy_for_the_obligation_keeps_it_done(string jurisdiction)
    {
        var (userId, tenantId) = await BusinessAsync(jurisdiction);
        var first = await _policies.SaveOwnAsync(tenantId, userId, null, Own("harassment_policy"));
        await _policies.SaveOwnAsync(tenantId, userId, null, Own("harassment_policy", "Our second policy"));

        Assert.True(await _policies.RemoveOwnAsync(tenantId, userId, first.OwnPolicyId!.Value));

        Assert.True((await LatestAsync(tenantId, "harassment_policy"))!.IsDone);
        Assert.True(Assert.Single(await _policies.ListAsync(tenantId), p => p.TemplateCode == "harassment_policy").IsCovered);
    }

    [Theory]
    [InlineData("ON")]
    [InlineData("QC")]
    public async Task Our_adopted_template_keeps_it_done(string jurisdiction)
    {
        var (userId, tenantId) = await BusinessAsync(jurisdiction);
        var template = await _policies.GetVersionAsync(jurisdiction, "harassment_policy");
        Assert.Equal(AdoptStatus.Adopted, (await _policies.AdoptAsync(tenantId, userId, template!.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => $"Value for {f.FieldCode}"), Today)).Status);
        var saved = await _policies.SaveOwnAsync(tenantId, userId, null, Own("harassment_policy"));
        Assert.StartsWith(AdoptionNote.OwnPolicyPrefix, (await LatestAsync(tenantId, "harassment_policy"))!.Note);

        Assert.True(await _policies.RemoveOwnAsync(tenantId, userId, saved.OwnPolicyId!.Value));

        Assert.True((await LatestAsync(tenantId, "harassment_policy"))!.IsDone);
    }

    [Fact]
    public async Task An_obligation_marked_done_by_hand_since_stays_done()
    {
        var (userId, tenantId) = await BusinessAsync("ON");
        var saved = await _policies.SaveOwnAsync(tenantId, userId, null, Own("harassment_policy"));
        var done = await LatestAsync(tenantId, "harassment_policy");
        await using (var connection = await Connections.OpenForTenantAsync(tenantId))
            await connection.ExecuteAsync("tenant.ObligationEvidence_Record",
                new { TenantId = tenantId, ActorUserId = userId, ObligationId = done!.ObligationId, IsDone = true, CompletedOn = Today.ToDateTime(TimeOnly.MinValue), Note = "Signed paper policy in the office" },
                commandType: System.Data.CommandType.StoredProcedure);

        Assert.True(await _policies.RemoveOwnAsync(tenantId, userId, saved.OwnPolicyId!.Value));

        var after = await LatestAsync(tenantId, "harassment_policy");
        Assert.True(after!.IsDone);
        Assert.Equal("Signed paper policy in the office", after.Note);
    }

    [Fact]
    public async Task An_own_policy_without_an_obligation_records_nothing_when_removed()
    {
        var (userId, tenantId) = await BusinessAsync("QC");
        var saved = await _policies.SaveOwnAsync(tenantId, userId, null, Own(null));
        var count = await EvidenceCountAsync(tenantId);

        Assert.True(await _policies.RemoveOwnAsync(tenantId, userId, saved.OwnPolicyId!.Value));

        Assert.Equal(count, await EvidenceCountAsync(tenantId));
    }

    [Fact]
    public void Notes_are_read_by_their_prefix_only()
    {
        Assert.Equal("Ours", AdoptionNote.OwnPolicyTitle("Own policy: Ours"));
        Assert.Null(AdoptionNote.OwnPolicyTitle("Own policy removed: Ours"));
        Assert.Equal("Ours", AdoptionNote.RemovedOwnPolicyTitle("Own policy removed: Ours"));
        Assert.Null(AdoptionNote.RemovedOwnPolicyTitle("Own policy: Ours"));
        Assert.Null(AdoptionNote.OwnPolicyTitle("Own policy: "));
        Assert.Null(AdoptionNote.OwnPolicyTitle("My own words"));
        Assert.Null(AdoptionNote.OwnPolicyTitle(null));
        Assert.Equal("2026.3", AdoptionNote.TemplateVersion("Complice template v2026.3"));
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx")))
            dir = dir.Parent;
        return dir!.FullName;
    }

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string)d.Element("value")!);

    [Fact]
    public void The_notes_removal_and_guide_texts_exist_in_both_languages()
    {
        var en = Texts("SharedResource.resx");
        var fr = Texts("SharedResource.fr.resx");

        Assert.Equal("Own policy: {0}", en["OwnPolicyNote"]);
        Assert.Equal("Politique de l'entreprise : {0}", fr["OwnPolicyNote"]);
        Assert.Equal("Own policy removed: {0}", en["OwnPolicyRemovedNote"]);
        Assert.Equal("Politique de l'entreprise retirée : {0}", fr["OwnPolicyRemovedNote"]);
        Assert.Contains("to do again", en["OwnPolicyRemoveIntro"]);
        Assert.Contains("redevient à faire", fr["OwnPolicyRemoveIntro"]);
        foreach (var texts in new[] { en, fr })
        {
            Assert.Contains("[[PolicyCoveredByOwn|", texts["UgPolicyNote5"]);
            Assert.Contains("[[OwnPolicyObligationLabel]]", texts["UgPolicyNote5"]);
            Assert.DoesNotMatch("(?i)complian|conforme|guarantee|garanti", texts["UgPolicyNote5"]);
            Assert.True(texts.ContainsKey("UgPolicyNote6"));
        }

        var binder = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "App", "Binder.cshtml.cs"));
        Assert.Contains("OwnPolicyNote", binder);
        Assert.Contains("OwnPolicyRemovedNote", binder);
    }
}
