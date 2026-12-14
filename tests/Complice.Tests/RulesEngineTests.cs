using System.Xml.Linq;
using Complice.Core.Data;
using Complice.Core.Rules;
using Dapper;

namespace Complice.Tests;

/// <summary>The Ontario rules engine against the local database: which obligations apply to which answers.</summary>
public class RulesEngineTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly ObligationData _obligations = new(Connections);

    private static Dictionary<string, string> Answers(
        string headcount = "n6_9", string sector = "retail", string ai = "no", string allInProvince = "yes") => new()
    {
        ["all_in_province"] = allInProvince,
        ["headcount"] = headcount,
        ["sector"] = sector,
        ["unionized"] = "no",
        ["ai_hiring"] = ai,
        ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
    };

    private async Task<HashSet<string>> CodesAsync(Dictionary<string, string> answers, DateOnly? asOf = null) =>
        (await _obligations.ForAnswersAsync("ON", answers, asOf)).Select(o => o.ObligationCode).ToHashSet();

    [Fact]
    public async Task Every_business_gets_the_basic_obligations()
    {
        var codes = await CodesAsync(Answers(headcount: "n1_5"));

        Assert.Superset(new HashSet<string> { "violence_policy", "harassment_policy", "ohs_poster", "awareness_training", "esa_poster" }, codes);
        Assert.DoesNotContain("ohs_policy", codes);
        Assert.DoesNotContain("pay_equity", codes);
    }

    [Theory]
    [InlineData("n6_9", "hs_representative", "pay_equity")]
    [InlineData("n10_19", "pay_equity", "jhsc")]
    [InlineData("n20_24", "jhsc", "hs_representative")]
    [InlineData("n25_49", "disconnect_policy", "hs_representative")]
    public async Task Headcount_thresholds_switch_obligations(string headcount, string included, string excluded)
    {
        var codes = await CodesAsync(Answers(headcount: headcount));

        Assert.Contains(included, codes);
        Assert.DoesNotContain(excluded, codes);
    }

    [Fact]
    public async Task AI_disclosure_needs_25_employees_and_AI_in_hiring()
    {
        Assert.Contains("ai_disclosure", await CodesAsync(Answers(headcount: "n25_49", ai: "yes")));
        Assert.DoesNotContain("ai_disclosure", await CodesAsync(Answers(headcount: "n25_49", ai: "no")));
        Assert.DoesNotContain("ai_disclosure", await CodesAsync(Answers(headcount: "n20_24", ai: "yes")));
    }

    [Fact]
    public async Task Working_at_heights_is_for_construction()
    {
        Assert.Contains("working_at_heights", await CodesAsync(Answers(sector: "construction")));
        Assert.DoesNotContain("working_at_heights", await CodesAsync(Answers(sector: "food")));
    }

    [Fact]
    public async Task Rules_apply_from_their_effective_date()
    {
        var answers = Answers(headcount: "n25_49");
        Assert.DoesNotContain("job_postings", await CodesAsync(answers, new DateOnly(2025, 12, 31)));
        Assert.Contains("job_postings", await CodesAsync(answers, new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public async Task A_changed_rule_shows_one_version_at_a_time()
    {
        var before = await _obligations.ForAnswersAsync("ON", Answers(headcount: "n20_24"), new DateOnly(2026, 12, 31));
        var after = await _obligations.ForAnswersAsync("ON", Answers(headcount: "n20_24"), new DateOnly(2027, 1, 1));

        Assert.Contains("December 31, 2026", Assert.Single(before, o => o.ObligationCode == "aoda_report").SummaryEn);
        Assert.DoesNotContain("2026", Assert.Single(after, o => o.ObligationCode == "aoda_report").SummaryEn);
    }

    [Fact]
    public async Task Nothing_applies_when_employees_work_in_several_provinces() =>
        Assert.Empty(await CodesAsync(Answers(headcount: "n50_99", allInProvince: "no")));

    [Fact]
    public async Task Every_obligation_has_french_text_and_an_official_source()
    {
        var all = await _obligations.ForAnswersAsync("ON", Answers(headcount: "n25_49", sector: "construction", ai: "yes"));

        Assert.All(all, o =>
        {
            Assert.False(string.IsNullOrWhiteSpace(o.TitleFr));
            Assert.False(string.IsNullOrWhiteSpace(o.SummaryFr));
            Assert.NotEmpty(o.Sources);
            Assert.All(o.Sources, s => Assert.Matches(@"^https://(www\.ontario\.ca|www\.wsib\.ca|payequity\.gov\.on\.ca)/", s.UrlEn));
        });
    }

    [Fact]
    public async Task Every_category_has_a_label_in_both_languages()
    {
        await using var connection = await Connections.OpenAsync();
        var categories = await connection.QueryAsync<string>("SELECT DISTINCT Category FROM rules.Obligation");

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Complice.slnx"))) dir = dir.Parent;
        foreach (var file in new[] { "SharedResource.resx", "SharedResource.fr.resx" })
        {
            var keys = XDocument.Load(Path.Combine(dir.FullName, "src", "Complice.Web", "Resources", file)).Root!
                .Elements("data").Select(d => (string)d.Attribute("name")!).ToHashSet();
            Assert.All(categories, c => Assert.Contains($"Category_{c}", keys));
            Assert.All(categories, c => Assert.Contains($"CategoryHeading_{c}", keys));
        }
    }

    [Fact]
    public async Task Public_pages_list_each_obligation_once_with_conditions_and_templates()
    {
        var all = await _obligations.PublicListAsync("ON", new DateOnly(2026, 12, 10));

        Assert.Equal(all.Count, all.Select(o => o.ObligationCode).Distinct().Count());
        Assert.Contains(all, o => o.ObligationCode == "job_postings");

        // Two versions: the one in force is shown, with the day the next one starts.
        var aoda = all.Single(o => o.ObligationCode == "aoda_report");
        Assert.Equal(new DateTime(2012, 1, 1), aoda.EffectiveFrom);
        Assert.Equal(new DateTime(2027, 1, 1), aoda.NextVersionFrom);

        var postings = all.Single(o => o.ObligationCode == "job_postings");
        Assert.Equal("job-postings", postings.Slug);
        Assert.Equal(["n25_49", "n50_99", "n100_plus"],
            postings.Conditions.Where(c => c.QuestionCode == "headcount").OrderBy(c => c.OptionOrder).Select(c => c.OptionCode).ToArray());
        Assert.All(postings.Conditions, c => Assert.False(string.IsNullOrWhiteSpace(c.QuestionFr)));

        Assert.Contains(all.Single(o => o.ObligationCode == "harassment_policy").Templates, t => t.TemplateCode == "harassment_policy");
        Assert.Empty(all.Single(o => o.ObligationCode == "violence_policy").Conditions);
    }

    [Fact]
    public async Task Public_pages_show_a_law_before_it_starts()
    {
        // Before January 1, 2026 the job posting rules are not in force yet but already have a page.
        var postings = (await _obligations.PublicListAsync("ON", new DateOnly(2025, 6, 1))).Single(o => o.ObligationCode == "job_postings");
        Assert.Equal(new DateTime(2026, 1, 1), postings.EffectiveFrom);
    }

    [Fact]
    public async Task Slugs_turn_back_into_codes() =>
        Assert.Equal("job_postings", PublicObligation.FromSlug("Job-Postings"));
}
