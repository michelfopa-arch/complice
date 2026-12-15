using Complice.Core.Data;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>Moving to a newer template version: answers carried over, new blanks, and the text comparison.</summary>
public class PolicyUpdatePlanTests
{
    private static TemplateField Field(string code, bool required = true, string? defaultValue = null) =>
        new(code, 10, code, code, null, null, required, 100, defaultValue);

    private static TemplateVersion Version(params TemplateField[] fields) => new() { Fields = fields };

    private static IReadOnlyList<DocumentBlock> Blocks(string body) =>
        TemplateRenderer.Render(body, new Dictionary<string, string?>(), f => $"[{f}]");

    [Fact]
    public void Carries_answers_over_and_asks_only_for_new_required_blanks()
    {
        var from = Version(Field("owner"), Field("phone", required: false));
        var to = Version(Field("owner"), Field("phone", required: false), Field("emergency", defaultValue: "911"), Field("deputy"), Field("note", required: false));

        var plan = PolicyUpdate.Plan(from, to, new Dictionary<string, string?> { ["owner"] = "Sophie", ["phone"] = "", ["old_field"] = "gone" });

        Assert.Equal("Sophie", plan.Values["owner"]);
        Assert.Equal("911", plan.Values["emergency"]);       // a new blank with a default needs nothing
        Assert.False(plan.Values.ContainsKey("old_field"));  // answers to removed blanks are dropped
        Assert.Equal(["emergency", "deputy", "note"], plan.NewFields.Select(f => f.FieldCode));
        Assert.Equal(["deputy"], plan.MissingFields.Select(f => f.FieldCode));
    }

    [Fact]
    public void A_required_answer_left_empty_before_must_be_filled_now()
    {
        var version = Version(Field("owner"));
        var plan = PolicyUpdate.Plan(version, version, new Dictionary<string, string?> { ["owner"] = "  " });

        Assert.Equal(["owner"], plan.MissingFields.Select(f => f.FieldCode));
        Assert.Empty(plan.NewFields);
    }

    [Fact]
    public void Same_text_has_no_changes()
    {
        var text = "## Policy\nOne.\n- a\n- b";
        Assert.Empty(PolicyUpdate.Group(PolicyUpdate.Compare(Blocks(text), Blocks(text))));
    }

    [Fact]
    public void A_changed_line_shows_as_removed_then_added_under_its_heading()
    {
        var before = Blocks("## Policy\nIntro.\n## Reporting\nReport to the owner.\n- by phone\n## Review\nEvery year.");
        var after = Blocks("## Policy\nIntro.\n## Reporting\nReport to the owner or the deputy.\n- by phone\n- by email\n## Review\nEvery year.");

        var changes = PolicyUpdate.Compare(before, after);
        Assert.Equal(after.Count + 1, changes.Count);  // every new block, plus the old line that was removed

        var group = Assert.Single(PolicyUpdate.Group(changes));
        Assert.Equal("Reporting", group.Heading!.PlainText);
        Assert.Equal(
            [(ChangeKind.Removed, "Report to the owner."), (ChangeKind.Added, "Report to the owner or the deputy."), (ChangeKind.Added, "by email")],
            group.Changes.Select(c => (c.Kind, c.Block.PlainText)));
    }

    [Fact]
    public void Changes_in_separate_sections_are_grouped_apart_and_kind_matters()
    {
        var before = Blocks("Opening.\n## A\nSame.\n## B\nGone.");
        var after = Blocks("Opening changed.\n## A\nSame.\n## B\n- Gone.");

        var groups = PolicyUpdate.Group(PolicyUpdate.Compare(before, after));

        Assert.Equal(2, groups.Count);
        Assert.Null(groups[0].Heading);  // before the first heading
        Assert.Equal("B", groups[1].Heading!.PlainText);
        Assert.Equal([ChangeKind.Removed, ChangeKind.Added], groups[1].Changes.Select(c => c.Kind));  // paragraph became a list item
    }

    [Fact]
    public void A_new_section_is_not_shown_under_the_heading_before_it()
    {
        var before = Blocks("## Investigation\nPromptly.\n## No reprisal\nNever.");
        var after = Blocks("## Investigation\nPromptly.\n## Outside investigator\nDone by HR Partners.\n## No reprisal\nNever.");

        var group = Assert.Single(PolicyUpdate.Group(PolicyUpdate.Compare(before, after)));

        Assert.Null(group.Heading);
        Assert.Equal(["Outside investigator", "Done by HR Partners."], group.Changes.Select(c => c.Block.PlainText));
    }

    [Fact]
    public void Lists_the_versions_between_the_adopted_one_and_the_current_one()
    {
        TemplateVersionInfo V(int id) => new() { TemplateVersionId = id, VersionLabel = $"v{id}" };
        IReadOnlyList<TemplateVersionInfo> history = [V(1), V(2), V(3), V(4)];

        Assert.Equal([2, 3], PolicyData.Between(history, 1, 3).Select(v => v.TemplateVersionId));
        Assert.Empty(PolicyData.Between(history, 3, 3));
        Assert.Empty(PolicyData.Between(history, 99, 3));
    }
}

/// <summary>
/// A business on an earlier version of a template, against the local database. The earlier version is a test row
/// dated before the real one, so the current version stays the same for every other test running alongside.
/// </summary>
// Same collection as PolicyUpdateEmailTests: both add a 2001 version of the Ontario violence_policy template.
[Collection("PolicyUpdate")]
public class PolicyUpdateDatabaseTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly PolicyData _policies = new(Connections);
    private readonly string _label = $"t{Guid.NewGuid():N}"[..20];
    private readonly string _email = $"test-{Guid.NewGuid():N}@test.complice.local";
    private int _userId;
    private int _tenantId;
    private int _oldVersionId;

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = _email });
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, "ON", "Update Test", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "office",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;

        _oldVersionId = await connection.QuerySingleAsync<int>("""
            INSERT INTO rules.TemplateVersion (TemplateId, VersionLabel, PublishedOn, BodyEn, BodyFr)
            OUTPUT inserted.TemplateVersionId
            SELECT TemplateId, @Label, '2001-01-01',
                   N'## Old' + NCHAR(10) + N'Signed by {{signed_by_name}}.', N'## Ancien' + NCHAR(10) + N'Signé par {{signed_by_name}}.'
            FROM rules.Template WHERE JurisdictionCode = 'ON' AND TemplateCode = 'violence_policy';
            """, new { Label = _label });
        await connection.ExecuteAsync("""
            EXEC sp_set_session_context N'TenantId', @TenantId;
            INSERT INTO tenant.AdoptedPolicy (TenantId, TemplateVersionId, ValuesJson, AdoptedOn, AdoptedByUserId)
            VALUES (@TenantId, @VersionId, N'{"signed_by_name":"Sophie","signed_by_title":"Owner"}', '2001-02-01', @UserId);
            """, new { TenantId = _tenantId, VersionId = _oldVersionId, UserId = _userId });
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
            DELETE FROM rules.TemplateVersion WHERE TemplateVersionId = @VersionId;
            """, new { UserId = _userId, TenantId = _tenantId, VersionId = _oldVersionId });
    }

    [Fact]
    public async Task An_earlier_version_is_flagged_explained_and_updated_with_the_answers_kept()
    {
        var current = (await _policies.GetVersionAsync("ON", "violence_policy"))!;
        var summary = Assert.Single(await _policies.ListAsync(_tenantId), p => p.TemplateCode == "violence_policy");
        Assert.True(summary.IsOutdated);
        Assert.Equal((_label, current.VersionLabel), (summary.AdoptedVersionLabel, summary.CurrentVersionLabel));

        var history = await _policies.HistoryAsync("ON", "violence_policy");
        Assert.Equal(_oldVersionId, history[0].TemplateVersionId);
        Assert.Contains(PolicyData.Between(history, _oldVersionId, current.TemplateVersionId), v => v.TemplateVersionId == current.TemplateVersionId);

        var adopted = (await _policies.GetLatestAdoptionAsync(_tenantId, "violence_policy"))!;
        var old = (await _policies.GetVersionAsync("ON", "violence_policy", _oldVersionId))!;
        var plan = PolicyUpdate.Plan(old, current, adopted.Values);
        Assert.Equal("Sophie", plan.Values["signed_by_name"]);
        Assert.Contains(plan.MissingFields, f => f.FieldCode == "report_to_name");
        Assert.DoesNotContain(plan.MissingFields, f => f.FieldCode == "emergency_contact");  // has a default

        var values = plan.Values.ToDictionary(v => v.Key, v => v.Value ?? "Filled now");
        Assert.Equal(AdoptStatus.Adopted, (await _policies.AdoptAsync(_tenantId, _userId, current.TemplateVersionId, values, Today)).Status);

        summary = Assert.Single(await _policies.ListAsync(_tenantId), p => p.TemplateCode == "violence_policy");
        Assert.False(summary.IsOutdated);
        Assert.Equal("Sophie", (await _policies.GetLatestAdoptionAsync(_tenantId, "violence_policy"))!.Values["signed_by_name"]);
    }

    [Fact]
    public async Task A_version_announced_for_later_shows_in_the_list()
    {
        await using var connection = await Connections.OpenAsync();
        var futureId = await connection.QuerySingleAsync<int>("""
            INSERT INTO rules.TemplateVersion (TemplateId, VersionLabel, PublishedOn, BodyEn, BodyFr, ChangeSummaryEn, ChangeSummaryFr)
            OUTPUT inserted.TemplateVersionId
            SELECT TemplateId, @Label, '2998-01-01', N'x', N'x', N'Why', N'Pourquoi'
            FROM rules.Template WHERE JurisdictionCode = 'ON' AND TemplateCode = 'ohs_policy';
            """, new { Label = _label });
        try
        {
            var summary = Assert.Single(await _policies.ListAsync(_tenantId), p => p.TemplateCode == "ohs_policy");
            Assert.Equal((_label, new DateTime(2998, 1, 1)), (summary.NextVersionLabel, summary.NextPublishedOn));

            var announced = Assert.Single(await _policies.HistoryAsync("ON", "ohs_policy"), v => v.TemplateVersionId == futureId);
            Assert.Equal(("Why", "Pourquoi"), (announced.ChangeSummary("en"), announced.ChangeSummary("fr")));
        }
        finally
        {
            await connection.ExecuteAsync("DELETE FROM rules.TemplateVersion WHERE TemplateVersionId = @Id", new { Id = futureId });
        }
    }

    [Fact]
    public async Task Every_version_after_the_first_says_why_in_both_languages()
    {
        // Seeded versions only: rows added by tests have labels starting with t ("test-future", "t1a2b...").
        await using var connection = await Connections.OpenAsync();
        var seeded = await connection.QueryAsync<(string Code, string Label, string? En, string? Fr, int Rank)>("""
            SELECT t.TemplateCode, v.VersionLabel, v.ChangeSummaryEn, v.ChangeSummaryFr,
                   ROW_NUMBER() OVER (PARTITION BY v.TemplateId ORDER BY v.PublishedOn, v.TemplateVersionId) AS Rank
            FROM rules.TemplateVersion v
            JOIN rules.Template t ON t.TemplateId = v.TemplateId
            WHERE v.VersionLabel NOT LIKE 't%'
            """);
        Assert.NotEmpty(seeded);
        Assert.All(seeded.Where(v => v.Rank > 1), v =>
            Assert.False(string.IsNullOrWhiteSpace(v.En) || string.IsNullOrWhiteSpace(v.Fr), $"{v.Code} {v.Label} has no change summary"));
    }
}
