using System.Xml.Linq;
using Complice.Core.Contracts;
using Complice.Core.Data;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Core.Text;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Quality round 7 (docs/qa/quality-loop.md, "7 (developer)"): a template the owner said their own policy covers
/// (tenant.OwnPolicy.ObligationCode, roadmap #40/#109) is no longer shown as required and not adopted: the policies
/// page card, its order and "Start here" (also the set-up redirect), the one-time purchase list and the obligation page
/// read the covered state from tenant.Policy_List. Removing the own policy brings "required" back; an own policy
/// without an obligation covers nothing. Both provinces. Also: a contract's "Uploaded ... by" leaves out "by" when no
/// name is known. The browser path "Quality round 7: ..." runs the page for real.
/// </summary>
public class QualityRound7OwnPolicyTests : IAsyncLifetime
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
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, jurisdiction, "Round Seven Test", jurisdiction == "QC" ? "fr" : "en", answers)).User!.TenantId!.Value;
        _tenants.Add(tenantId);
        return (userId, tenantId);
    }

    private static OwnPolicyInput Own(string? obligationCode) =>
        new("Our respect at work policy", "Notre politique de respect au travail", "We do not accept harassment.", "Nous n'acceptons pas le harcèlement.", obligationCode, Today);

    private async Task<PolicySummary> TemplateAsync(int tenantId, string code = "harassment_policy") =>
        Assert.Single(await _policies.ListAsync(tenantId), p => p.TemplateCode == code);

    [Theory]
    [InlineData("ON", "ohs_policy")]
    [InlineData("ON", "harassment_policy")]
    [InlineData("QC", "harassment_policy")]
    public async Task An_own_policy_for_the_obligation_covers_the_template_until_it_is_removed(string jurisdiction, string code)
    {
        var (userId, tenantId) = await BusinessAsync(jurisdiction);
        var before = await TemplateAsync(tenantId, code);
        Assert.True(before.IsRequired);
        Assert.True(before.IsRequiredToAdopt);
        Assert.False(before.IsCovered);
        var startBefore = PolicyList.StartHere(await _policies.ListAsync(tenantId));
        Assert.Equal(jurisdiction == "QC" ? "harassment_policy" : "ohs_policy", startBefore);

        var saved = await _policies.SaveOwnAsync(tenantId, userId, null, Own(code));
        Assert.Equal(OwnPolicySaveStatus.Saved, saved.Status);

        var covered = await TemplateAsync(tenantId, code);
        Assert.True(covered.IsRequired);              // still what the answers say
        Assert.True(covered.IsCovered);
        Assert.False(covered.IsRequiredToAdopt);
        Assert.Null(covered.AdoptedPolicyId);         // our template is not adopted: only the owner's choice is repeated
        Assert.Equal(saved.OwnPolicyId, covered.CoveredByOwnPolicyId);
        Assert.Equal("Our respect at work policy", covered.CoveredByTitle("en"));
        Assert.Equal("Notre politique de respect au travail", covered.CoveredByTitle("fr"));
        var list = await _policies.ListAsync(tenantId);
        Assert.NotEqual(code, PolicyList.StartHere(list));
        Assert.NotNull(PolicyList.StartHere(list));
        Assert.All(list.Where(p => p.TemplateCode != code), p => Assert.False(p.IsCovered));
        // Each province lists only its own templates.
        if (jurisdiction == "QC") Assert.Equal(4, list.Count);

        Assert.True(await _policies.RemoveOwnAsync(tenantId, userId, saved.OwnPolicyId!.Value));
        var after = await TemplateAsync(tenantId, code);
        Assert.False(after.IsCovered);
        Assert.True(after.IsRequiredToAdopt);
        Assert.Equal(startBefore, PolicyList.StartHere(await _policies.ListAsync(tenantId)));
    }

    [Theory]
    [InlineData("ON")]
    [InlineData("QC")]
    public async Task An_own_policy_without_an_obligation_covers_nothing(string jurisdiction)
    {
        var (userId, tenantId) = await BusinessAsync(jurisdiction);
        Assert.Equal(OwnPolicySaveStatus.Saved, (await _policies.SaveOwnAsync(tenantId, userId, null, Own(null))).Status);

        var list = await _policies.ListAsync(tenantId);
        Assert.All(list, p => Assert.False(p.IsCovered));
        Assert.True((await TemplateAsync(tenantId)).IsRequiredToAdopt);
        Assert.Equal(jurisdiction == "QC" ? "harassment_policy" : "ohs_policy", PolicyList.StartHere(list));
    }

    [Fact]
    public async Task Another_business_own_policy_never_covers_a_template()
    {
        var (userId, tenantId) = await BusinessAsync("ON");
        var (_, otherTenantId) = await BusinessAsync("ON");
        await _policies.SaveOwnAsync(tenantId, userId, null, Own("harassment_policy"));

        Assert.True((await TemplateAsync(tenantId)).IsCovered);
        Assert.False((await TemplateAsync(otherTenantId)).IsCovered);
    }

    private static PolicySummary Template(string code, bool required, bool covered = false, int? adopted = null, bool canAdopt = true) => new()
    {
        TemplateCode = code, ObligationCode = code, IsRequired = required, AdoptedPolicyId = adopted, CanAdopt = canAdopt,
        CoveredByOwnPolicyId = covered ? 7 : null, CoveredByTitleEn = covered ? "Ours" : null,
    };

    [Fact]
    public void Start_here_skips_covered_templates_and_covered_ones_follow_the_required_ones()
    {
        var policies = new[] { Template("a", required: true, covered: true), Template("b", required: false), Template("c", required: true) };

        Assert.Equal(["c", "a", "b"], PolicyList.Ordered(policies).Select(p => p.TemplateCode));
        Assert.Equal("c", PolicyList.StartHere(policies));
        // Every required one covered: the first other template, as before for a business with nothing required.
        Assert.Equal("b", PolicyList.StartHere([Template("a", true, covered: true), Template("b", false)]));
        // Nothing left that no own policy covers.
        Assert.Null(PolicyList.StartHere([Template("a", true, covered: true)]));
        // Once one of our templates is adopted, no "Start here", as before.
        Assert.Null(PolicyList.StartHere([Template("a", true, covered: true), Template("c", true, adopted: 3)]));
        // An adopted required template keeps its place before the covered ones.
        Assert.Equal(["c", "a"], PolicyList.Ordered([Template("a", true, covered: true), Template("c", true, adopted: 3)]).Select(p => p.TemplateCode));
    }

    [Fact]
    public void A_covered_title_falls_back_to_the_other_language()
    {
        var english = Template("a", true, covered: true);
        Assert.Equal("Ours", english.CoveredByTitle("fr"));
        Assert.Null(Template("b", true).CoveredByTitle("en"));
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
    public void The_covered_wording_repeats_the_owner_choice_in_both_languages()
    {
        var en = Texts("SharedResource.resx");
        var fr = Texts("SharedResource.fr.resx");

        Assert.Equal("Replaced by your own policy “{0}”", en["PolicyCoveredByOwn"]);
        Assert.Equal("Remplacé par votre propre politique « {0} »", fr["PolicyCoveredByOwn"]);
        Assert.Equal("You said your own policy replaces this template. We do not check its content.", en["PolicyCoveredByOwnHint"]);
        Assert.Equal("Vous avez indiqué que votre propre politique remplace ce modèle. Nous n'en vérifions pas le contenu.", fr["PolicyCoveredByOwnHint"]);
        Assert.Equal("Use our template instead", en["PolicyUseOurTemplate"]);
        Assert.Equal("Utiliser plutôt notre modèle", fr["PolicyUseOurTemplate"]);
        foreach (var text in new[] { en["PolicyCoveredByOwn"], en["PolicyCoveredByOwnHint"], fr["PolicyCoveredByOwn"], fr["PolicyCoveredByOwnHint"] })
            Assert.DoesNotMatch("(?i)complian|conform|complete|verified|vérifiée|approved|approuvée", text);

        var page = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "App", "Policies.cshtml"));
        Assert.Contains("PolicyCoveredByOwn", page);
        Assert.Contains("PolicyUseOurTemplate", page);
        Assert.Contains("PolicyCoveredByOwn", File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "App", "Billing.cshtml")));
        Assert.Contains("PolicyCoveredByOwn", File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "App", "Obligation.cshtml")));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("  ", null)]
    [InlineData("Alex Martin", "Alex Martin")]
    public void A_contract_names_its_uploader_only_when_a_name_is_known(string? createdBy, string? expected) =>
        Assert.Equal(expected, new ContractDetail { CreatedBy = createdBy }.UploadedByName);

    [Fact]
    public void A_contract_page_shows_no_dash_for_an_unknown_uploader()
    {
        var page = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "App", "Contract.cshtml"));
        Assert.DoesNotContain("\"—\"", page);
        Assert.Contains("ContractUploadedOn", page);
        Assert.Equal("Uploaded on {0}", Texts("SharedResource.resx")["ContractUploadedOn"]);
        Assert.Equal("Téléversé le {0}", Texts("SharedResource.fr.resx")["ContractUploadedOn"]);
    }
}
