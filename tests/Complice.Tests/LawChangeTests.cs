using Complice.Core.Data;
using Complice.Core.LawChanges;
using Dapper;

namespace Complice.Tests;

/// <summary>The law-change tool (roadmap #18): checks, the SQL it generates, and the committed Seed/LawChanges.sql.</summary>
public class LawChangeTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) return dir.FullName;
        throw new InvalidOperationException("Repository root not found.");
    }

    private static LawChange Template(string bodyEn, string bodyFr, params LawChangeField[] fields) => new()
    {
        Kind = LawChange.TemplateKind, Jurisdiction = "ON", Template = "harassment_policy", VersionLabel = "2999.1",
        PublishedOn = new DateOnly(2999, 1, 1), ChangeSummaryEn = "New contact.", ChangeSummaryFr = "Nouveau contact.",
        BodyEn = bodyEn, BodyFr = bodyFr, Fields = fields.ToList(), Name = "2999-01-01-template-harassment_policy-2999.1",
    };

    private static readonly LawChangeField Contact = new() { Code = "contact_name", LabelEn = "Contact", LabelFr = "Contact", SortOrder = 10 };

    [Fact]
    public void A_complete_template_change_passes()
    {
        var change = Template("## Policy\n{{business_name}} names {{contact_name}}.\n- One", "## Politique\n{{business_name}} nomme {{contact_name}}.\n- Un", Contact);
        Assert.Empty(change.Validate());
    }

    [Fact]
    public void Placeholders_must_match_the_fields_in_both_languages()
    {
        var errors = Template("## Policy\n{{contact_name}} and {{unknown}}.", "## Politique\nPersonne.", Contact).Validate();
        Assert.Contains(errors, e => e.Contains("{{unknown}}"));
        Assert.Contains(errors, e => e.Contains("\"contact_name\" is never used in the French text"));
    }

    /// <summary>2026-12-20: a 322-character French hint passed the check and stopped the database publish halfway (the
    /// column holds 300), leaving a version without its fields.</summary>
    [Fact]
    public void A_label_or_hint_longer_than_its_column_is_caught()
    {
        var longHint = Contact with { HintFr = new string('x', 301), LabelEn = new string('y', 201) };
        var errors = Template("## Policy\n{{contact_name}}.", "## Politique\n{{contact_name}}.", longHint).Validate();
        Assert.Contains(errors, e => e.Contains("hintFr is 301 characters, at most 300"));
        Assert.Contains(errors, e => e.Contains("labelEn is 201 characters, at most 200"));
        Assert.Empty(Template("## Policy\n{{contact_name}}.", "## Politique\n{{contact_name}}.", Contact with { HintFr = new string('x', 300) }).Validate());
    }

    [Fact]
    public void A_heading_or_list_item_missing_in_one_language_is_caught()
    {
        var errors = Template("## A\n- one\n- two", "## A\n- un").Validate();
        Assert.Contains(errors, e => e.Contains("differ in shape"));
    }

    [Fact]
    public void Summaries_and_sources_are_required()
    {
        Assert.Contains(Template("x", "x") with { ChangeSummaryFr = " " } is var t ? t.Validate() : [], e => e.Contains("changeSummaryEn and changeSummaryFr"));
        var rule = new LawChange
        {
            Kind = LawChange.RuleKind, Obligation = "ohs_policy", EffectiveFrom = new DateOnly(2999, 1, 1), Category = "policy",
            TitleEn = "T", TitleFr = "T", SummaryEn = "S", SummaryFr = "S", Sources = [new("Act", "Loi", "http://example.com", null)],
        };
        Assert.Contains(rule.Validate(), e => e.Contains("https://"));
        Assert.Contains((rule with { Sources = [] }).Validate(), e => e.Contains("at least one official source"));
        Assert.Contains((rule with { Category = "other" }).Validate(), e => e.Contains("category must be one of"));
    }

    [Fact]
    public async Task Database_checks_need_an_existing_template_and_a_later_label()
    {
        var data = new LawChangeData(Connections);
        Assert.Contains(await data.CheckAsync(Template("x", "x") with { Template = "no_such_template" }), e => e.Contains("no template"));
        Assert.Contains(await data.CheckAsync(Template("x", "x") with { VersionLabel = "2000.1" }), e => e.Contains("must come after"));
        Assert.Empty(await data.CheckAsync(Template("x", "x")));
        Assert.True(LawChangeData.CompareLabels("2026.10", "2026.2") > 0);
    }

    [Fact]
    public async Task Generated_sql_adds_a_template_version_with_its_fields_and_can_run_again()
    {
        var change = Template("## Policy\n{{business_name}} names {{contact_name}} ({{contact_title}}).",
            "## Politique\n{{business_name}} nomme {{contact_name}} ({{contact_title}}).",
            Contact, new LawChangeField { Code = "contact_title", LabelEn = "Title", LabelFr = "Poste", SortOrder = 20, Translatable = true });
        var sql = LawChange.BuildSql([change]);

        await using var connection = await Connections.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(sql, transaction: transaction);
        await connection.ExecuteAsync(sql, transaction: transaction);
        var fields = (await connection.QueryAsync<(string FieldCode, bool IsTranslatable)>("""
            SELECT f.FieldCode, f.IsTranslatable FROM rules.TemplateField f
            JOIN rules.TemplateVersion v ON v.TemplateVersionId = f.TemplateVersionId
            JOIN rules.Template t ON t.TemplateId = v.TemplateId
            WHERE t.TemplateCode = 'harassment_policy' AND v.VersionLabel = '2999.1' ORDER BY f.SortOrder
            """, transaction: transaction)).ToList();
        await transaction.RollbackAsync();

        Assert.Equal([("contact_name", false), ("contact_title", true)], fields);
    }

    [Fact]
    public async Task Generated_sql_ends_the_current_rule_version_and_adds_the_new_one_with_its_conditions_and_sources()
    {
        var current = (await new LawChangeData(Connections).CurrentRuleAsync("ON", "ohs_policy"))!.Value;
        var change = new LawChange
        {
            Kind = LawChange.RuleKind, Obligation = "ohs_policy", EffectiveFrom = new DateOnly(2999, 1, 1), Category = "policy", SortOrder = 10,
            ReviewMonths = 12, TitleEn = "New title", TitleFr = "Nouveau titre", SummaryEn = "S", SummaryFr = "S",
            Conditions = current.Conditions.Take(1).ToList(), Sources = [new("Act", "Loi", "https://www.ontario.ca/laws/statute/90o01", null)],
            Name = "2999-01-01-rule-ohs_policy",
        };
        Assert.Empty(change.Validate());
        var sql = LawChange.BuildSql([change]);

        await using var connection = await Connections.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(sql, transaction: transaction);
        await connection.ExecuteAsync(sql, transaction: transaction);
        var rows = (await connection.QueryAsync<(DateTime From, DateTime? To, string TitleEn, int Conditions, int Sources)>("""
            SELECT o.EffectiveFrom, o.EffectiveTo, o.TitleEn,
                   (SELECT COUNT(*) FROM rules.ObligationCondition c WHERE c.ObligationId = o.ObligationId),
                   (SELECT COUNT(*) FROM rules.ObligationSource s WHERE s.ObligationId = o.ObligationId)
            FROM rules.Obligation o WHERE o.JurisdictionCode = 'ON' AND o.ObligationCode = 'ohs_policy' ORDER BY o.EffectiveFrom
            """, transaction: transaction)).ToList();
        await transaction.RollbackAsync();

        Assert.Equal(new DateTime(2999, 1, 1), rows[^2].To);
        Assert.Equal((new DateTime(2999, 1, 1), (DateTime?)null, "New title", current.Conditions.Count > 0 ? 1 : 0, 1),
            (rows[^1].From, rows[^1].To, rows[^1].TitleEn, rows[^1].Conditions, rows[^1].Sources));
    }

    [Fact]
    public void The_committed_LawChanges_sql_matches_the_folders()
    {
        var root = RepositoryRoot();
        var changes = LawChange.LoadAll(Path.Combine(root, "src", "Complice.Database", "LawChanges"));
        foreach (var change in changes) Assert.True(change.Validate().Count == 0, $"{change.Name}: {string.Join("; ", change.Validate())}");
        var committed = File.ReadAllText(Path.Combine(root, "src", "Complice.Database", "Seed", "LawChanges.sql")).Replace("\r\n", "\n");
        Assert.True(committed == LawChange.BuildSql(changes), "Seed/LawChanges.sql is out of date: run .\\scripts\\law-change.ps1 build");
    }
}
