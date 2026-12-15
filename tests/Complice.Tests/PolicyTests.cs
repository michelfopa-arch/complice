using Complice.Core.Data;
using Complice.Core.Policies;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

public class TemplateRendererTests
{
    private static readonly Dictionary<string, string?> Values = new() { ["name"] = "Sophie <b>Tremblay</b>", ["empty"] = " " };

    [Fact]
    public void Reads_headings_list_items_and_paragraphs()
    {
        var blocks = TemplateRenderer.Render("## Title\r\nFirst paragraph.\n\n- one\n- two\nLast.", Values, f => $"[{f}]");

        Assert.Equal([BlockKind.Heading, BlockKind.Paragraph, BlockKind.ListItem, BlockKind.ListItem, BlockKind.Paragraph], blocks.Select(b => b.Kind));
        Assert.Equal("Title", blocks[0].PlainText);
    }

    [Fact]
    public void Fills_blanks_and_marks_missing_ones()
    {
        var block = Assert.Single(TemplateRenderer.Render("Report to {{name}}, then {{empty}} or {{unknown}}.", Values, f => $"[{f}]"));

        Assert.Equal("Report to Sophie <b>Tremblay</b>, then [empty] or [unknown].", block.PlainText);
        Assert.Contains(block.Segments, s => s is { IsField: true, IsMissing: false, Text: "Sophie <b>Tremblay</b>" });
        Assert.Equal(2, block.Segments.Count(s => s.IsMissing));
    }

    [Fact]
    public void A_blank_alone_on_its_line_prints_each_line_of_a_long_answer()
    {
        var values = new Dictionary<string, string?> { ["risks"] = "- Wet floor\n## Not a heading\n\n  - Heavy boxes  ", ["who"] = "Alex\nRoy" };
        var blocks = TemplateRenderer.Render("## Risks\n{{risks}}\nAsk {{who}}.", values, f => $"[{f}]");

        Assert.Equal([BlockKind.Heading, BlockKind.ListItem, BlockKind.Paragraph, BlockKind.ListItem, BlockKind.Paragraph], blocks.Select(b => b.Kind));
        Assert.Equal(["Risks", "Wet floor", "## Not a heading", "Heavy boxes", "Ask Alex\nRoy."], blocks.Select(b => b.PlainText));
        Assert.All(blocks.Skip(1).Take(3), b => Assert.True(Assert.Single(b.Segments).IsField));
    }

    [Theory]
    [InlineData(800, "- Wet floor \r\n\r\n  -  Heavy   boxes", "- Wet floor\n- Heavy boxes")]
    [InlineData(100, "Alex\r\n  Roy", "Alex Roy")]
    [InlineData(800, "  one line  ", "one line")]
    public void A_big_box_keeps_its_lines_and_a_small_one_does_not(int maxLength, string typed, string saved) =>
        Assert.Equal(saved, PolicyValues.Clean(typed, maxLength));

    [Fact]
    public void Lists_the_fields_a_body_uses() =>
        Assert.Equal(["a", "b"], TemplateRenderer.FieldsUsed("{{a}} and {{b}} and {{a}}"));

    /// <summary>QA-005: "adopted on ... by" names the person typed in the policy, not the login email.</summary>
    [Theory]
    [InlineData("{\"signed_by_name\":\"Nadia Côté\"}", "Nadia Côté")]
    [InlineData("{\"signed_by_name:fr\":\"Nadia Côté\"}", "Nadia Côté")]
    [InlineData("{\"signed_by_name\":\"  \"}", "owner@example.com")]
    [InlineData("{}", "owner@example.com")]
    public void Adopted_by_is_the_name_typed_else_the_account(string valuesJson, string expected) =>
        Assert.Equal(expected, PolicyValues.AdoptedByName(
            new AdoptedPolicy { ValuesJson = valuesJson, AdoptedBy = "owner@example.com" }, "en"));
}

/// <summary>Templates and adoption against the local database, for a new test business each time.</summary>
public class PolicyDatabaseTests : IAsyncLifetime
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
        var created = await new BusinessData(Connections).CreateAsync(_userId, "ON", "Policy Test", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "office",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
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
        template.Fields.ToDictionary(f => f.FieldCode, f => $"Value for {f.FieldCode}");

    [Theory]
    [InlineData("ON", "ohs_policy")]
    [InlineData("ON", "violence_policy")]
    [InlineData("ON", "harassment_policy")]
    [InlineData("ON", "disconnect_policy")]
    [InlineData("ON", "monitoring_policy")]
    [InlineData("QC", "harassment_policy")]          // roadmap #29
    [InlineData("QC", "prevention_action_plan")]
    [InlineData("QC", "prevention_program")]
    [InlineData("QC", "privacy_policy")]            // roadmap #32
    public async Task Every_blank_of_both_languages_is_a_field_or_filled_by_the_app(string jurisdiction, string code)
    {
        var template = await _policies.GetVersionAsync(jurisdiction, code);
        Assert.NotNull(template);

        var known = template!.Fields.Select(f => f.FieldCode)
            .Append(TemplateRenderer.BusinessNameField).Append(TemplateRenderer.AdoptedOnField).Append(TemplateRenderer.PreparedOnField).ToHashSet();
        var english = TemplateRenderer.FieldsUsed(template.BodyEn);
        var french = TemplateRenderer.FieldsUsed(template.BodyFr);

        Assert.All(english, f => Assert.Contains(f, known));
        Assert.Equal(english.Order(), french.Order());
        Assert.All(template.Fields, f => Assert.Contains(f.FieldCode, english));
        Assert.All(template.Fields, f => Assert.False(string.IsNullOrWhiteSpace(f.LabelFr)));
    }

    [Fact]
    public async Task Adopting_saves_the_policy_and_marks_the_obligation_done()
    {
        var template = (await _policies.GetVersionAsync("ON", "harassment_policy"))!;

        var result = await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, Filled(template), Today);

        Assert.Equal(AdoptStatus.Adopted, result.Status);
        var latest = await _policies.GetLatestAdoptionAsync(_tenantId, "harassment_policy");
        Assert.Equal(result.AdoptedPolicyId, latest!.AdoptedPolicyId);
        Assert.Equal("Value for report_to_name", latest.Values["report_to_name"]);

        var obligation = Assert.Single(await new ObligationData(Connections).ForTenantAsync(_tenantId), o => o.ObligationCode == "harassment_policy");
        Assert.Equal(ObligationStatus.Done, obligation.Status);

        var summary = Assert.Single(await _policies.ListAsync(_tenantId), p => p.TemplateCode == "harassment_policy");
        Assert.True(summary.IsRequired);
        Assert.Equal(template.VersionLabel, summary.AdoptedVersionLabel);
        Assert.False(summary.IsOutdated);
    }

    [Fact]
    public async Task Job_titles_and_descriptions_are_answered_per_language_and_one_language_is_enough()
    {
        var template = (await _policies.GetVersionAsync("ON", "monitoring_policy"))!;
        Assert.Equal(["methods", "circumstances", "purposes", "contact_title", "signed_by_title"],
            template.Fields.Where(f => f.IsTranslatable).Select(f => f.FieldCode));

        var values = template.Fields.Where(f => !f.IsTranslatable).ToDictionary(f => f.FieldCode, f => "Sophie");
        foreach (var field in template.Fields.Where(f => f.IsTranslatable))
            values[PolicyValues.Key(field.FieldCode, "fr")] = $"Réponse {field.FieldCode}";

        var result = await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today);

        Assert.Equal(AdoptStatus.Adopted, result.Status);
        var latest = (await _policies.GetLatestAdoptionAsync(_tenantId, "monitoring_policy"))!;
        Assert.Equal("Réponse methods", PolicyValues.Answer(latest.Values, "methods", "en"));

        values.Remove(PolicyValues.Key("methods", "fr"));
        Assert.Equal(AdoptStatus.FieldsMissing, (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today)).Status);
    }

    [Fact]
    public async Task Adopting_again_adds_a_row_and_the_latest_is_in_force()
    {
        var template = (await _policies.GetVersionAsync("ON", "ohs_policy"))!;
        var first = await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, Filled(template), Today.AddDays(-30));
        var values = Filled(template);
        values["signed_by_name"] = "New owner";
        var second = await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today);

        Assert.NotEqual(first.AdoptedPolicyId, second.AdoptedPolicyId);
        Assert.Equal("New owner", (await _policies.GetLatestAdoptionAsync(_tenantId, "ohs_policy"))!.Values["signed_by_name"]);

        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        Assert.Equal(2, await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId", new { TenantId = _tenantId }));
    }

    [Fact]
    public async Task Missing_fields_future_dates_and_old_versions_are_refused()
    {
        var template = (await _policies.GetVersionAsync("ON", "violence_policy"))!;

        var missing = Filled(template);
        missing["report_to_name"] = " ";
        Assert.Equal(AdoptStatus.FieldsMissing, (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, missing, Today)).Status);
        Assert.Equal(AdoptStatus.InvalidDate, (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, Filled(template), Today.AddDays(1))).Status);

        // A version published in the future is not current yet.
        await using var connection = await Connections.OpenAsync();
        var futureId = await connection.QuerySingleAsync<int>("""
            INSERT INTO rules.TemplateVersion (TemplateId, VersionLabel, PublishedOn, BodyEn, BodyFr)
            OUTPUT inserted.TemplateVersionId
            SELECT TemplateId, 'test-future', '2999-01-01', N'x', N'x' FROM rules.Template WHERE TemplateCode = 'violence_policy'
            """);
        try
        {
            Assert.Equal(AdoptStatus.NotCurrent, (await _policies.AdoptAsync(_tenantId, _userId, futureId, Filled(template), Today)).Status);
            Assert.Equal(template.TemplateVersionId, (await _policies.GetVersionAsync("ON", "violence_policy"))!.TemplateVersionId);
        }
        finally
        {
            await connection.ExecuteAsync("DELETE FROM rules.TemplateVersion WHERE TemplateVersionId = @Id", new { Id = futureId });
        }
    }

    [Fact]
    public async Task Every_template_belongs_to_an_obligation()
    {
        await using var connection = await Connections.OpenAsync();
        var orphans = await connection.QueryAsync<string>("""
            SELECT t.TemplateCode FROM rules.Template t
            WHERE NOT EXISTS (SELECT 1 FROM rules.Obligation o WHERE o.JurisdictionCode = t.JurisdictionCode AND o.ObligationCode = t.ObligationCode)
            """);
        Assert.Empty(orphans);
    }

    [Fact]
    public void The_prepared_date_is_kept_from_the_first_adoption()
    {
        var first = new DateOnly(2026, 3, 1);
        Assert.Equal("2026-03-01", PolicyValues.PreparedOn(null, first));

        var earlier = new AdoptedPolicy { AdoptedOn = new DateTime(2026, 3, 1), ValuesJson = """{"prepared_on":"2025-02-15"}""" };
        Assert.Equal("2025-02-15", PolicyValues.PreparedOn(earlier, new DateOnly(2026, 12, 10)));

        var withoutDate = new AdoptedPolicy { AdoptedOn = new DateTime(2026, 3, 1), ValuesJson = "{}" };
        Assert.Equal("2026-03-01", PolicyValues.PreparedOn(withoutDate, new DateOnly(2026, 12, 10)));
    }

    [Fact]
    public void Long_answers_become_one_line_cut_to_the_field_length() =>
        Assert.Equal("Cameras at the door. GPS", PolicyValues.Clean("  Cameras at the door.\r\n\r\nGPS in vans ", 24));

    [Fact]
    public async Task Another_business_cannot_see_the_adopted_policy()
    {
        var template = (await _policies.GetVersionAsync("ON", "ohs_policy"))!;
        await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, Filled(template), Today);

        await using var other = await Connections.OpenForTenantAsync(1);
        var rows = await other.QueryAsync("tenant.AdoptedPolicy_GetLatest",
            new { TenantId = _tenantId, TemplateCode = "ohs_policy" }, commandType: System.Data.CommandType.StoredProcedure);
        Assert.Empty(rows);
    }
}
