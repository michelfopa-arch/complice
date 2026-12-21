using Complice.Core.Data;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>The Québec rules (roadmap #28) against the local database: which obligations apply to which answers.</summary>
public class QuebecRulesTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly ObligationData _obligations = new(Connections);

    private static Dictionary<string, string> Answers(
        string headcount = "n6_9", string sector = "retail", string payroll = "no", string allInProvince = "yes") => new()
    {
        ["all_in_province"] = allInProvince,
        ["headcount"] = headcount,
        ["sector"] = sector,
        ["unionized"] = "no",
        ["payroll_2m"] = payroll,
    };

    private async Task<HashSet<string>> CodesAsync(Dictionary<string, string> answers, DateOnly? asOf = null) =>
        (await _obligations.ForAnswersAsync("QC", answers, asOf)).Select(o => o.ObligationCode).ToHashSet();

    [Fact]
    public async Task Every_employer_has_the_harassment_policy_cnesst_registration_first_aid_french_and_privacy()
    {
        var codes = await CodesAsync(Answers(headcount: "n1_5"));
        Assert.Superset(new HashSet<string> { "harassment_policy", "cnesst_registration", "first_aid", "french_at_work", "privacy_officer" }, codes);
        Assert.DoesNotContain("pay_equity", codes);
        Assert.DoesNotContain("francization", codes);
    }

    [Fact]
    public async Task Each_obligation_says_which_answer_made_it_appear()
    {
        // Roadmap #94: the "why" line comes from the rule's conditions and the answers that match them, not from text
        // written per obligation. A rule without conditions has no reason row: it may apply to every employer.
        var obligations = (await _obligations.ForAnswersAsync("QC", Answers(headcount: "n25_49", payroll: "yes")))
            .ToDictionary(o => o.ObligationCode);
        var francization = Assert.Single(obligations["francization"].Reasons);
        Assert.Equal("headcount", francization.QuestionCode);
        Assert.Equal("n25_49", francization.OptionCode);   // the business's own answer, not every allowed option
        Assert.False(string.IsNullOrWhiteSpace(francization.Question("fr")));
        Assert.False(string.IsNullOrWhiteSpace(francization.Option("en")));
        Assert.Equal("payroll_2m", Assert.Single(obligations["training_1pct"].Reasons).QuestionCode);
        Assert.Empty(obligations["harassment_policy"].Reasons);
        Assert.All(obligations.Values, o => Assert.NotEmpty(o.Sources));   // each line links to its official source
    }

    [Fact]
    public async Task The_french_at_work_summary_follows_Charter_section_41_from_December_15_2026()
    {
        // Legal checker 2026-12-15: s. 41 (4°) names application forms, documents on working conditions and training
        // documents. A new row version, never a change of the old row's meaning.
        var before = (await _obligations.ForAnswersAsync("QC", Answers(), new DateOnly(2026, 12, 14))).Single(o => o.ObligationCode == "french_at_work");
        var after = (await _obligations.ForAnswersAsync("QC", Answers(), new DateOnly(2026, 12, 15))).Single(o => o.ObligationCode == "french_at_work");
        Assert.NotEqual(before.ObligationId, after.ObligationId);
        Assert.Contains("the documents your employees need for their work", before.SummaryEn);
        Assert.Contains("s. 41", after.SummaryEn);
        Assert.Contains("art. 41", after.SummaryFr);
        Assert.Contains("documents de formation", after.SummaryFr);
        Assert.Contains("training documents", after.SummaryEn);
        Assert.Contains(after.Sources, s => s.UrlFr == "https://www.legisquebec.gouv.qc.ca/fr/document/lc/C-11" && s.TitleFr.Contains("article 41"));
    }

    [Theory]
    [InlineData("n6_9", new[] { "prevention_action_plan", "hs_liaison_officer" }, new[] { "prevention_program", "hs_committee", "pay_equity" })]
    [InlineData("n10_19", new[] { "prevention_action_plan", "pay_equity" }, new[] { "prevention_program", "francization" })]
    [InlineData("n20_24", new[] { "prevention_program", "hs_committee", "pay_equity" }, new[] { "prevention_action_plan", "hs_liaison_officer", "francization" })]
    [InlineData("n25_49", new[] { "prevention_program", "francization" }, new[] { "prevention_action_plan" })]
    public async Task Prevention_pay_equity_and_francization_follow_the_number_of_employees(string headcount, string[] expected, string[] absent)
    {
        var codes = await CodesAsync(Answers(headcount: headcount));
        Assert.Superset(expected.ToHashSet(), codes);
        Assert.All(absent, code => Assert.DoesNotContain(code, codes));
    }

    [Fact]
    public async Task The_one_percent_training_rule_needs_a_payroll_over_two_million()
    {
        Assert.Contains("training_1pct", await CodesAsync(Answers(payroll: "yes")));
        Assert.DoesNotContain("training_1pct", await CodesAsync(Answers(payroll: "no")));
    }

    [Fact]
    public async Task The_prevention_mechanisms_start_on_October_1_2025()
    {
        Assert.DoesNotContain("prevention_action_plan", await CodesAsync(Answers(), new DateOnly(2025, 9, 30)));
        Assert.Contains("prevention_action_plan", await CodesAsync(Answers(), new DateOnly(2025, 10, 1)));
    }

    [Fact]
    public async Task Employees_outside_Quebec_get_no_list()
    {
        Assert.Empty(await CodesAsync(Answers(headcount: "n50_99", allInProvince: "no")));
    }

    [Fact]
    public async Task Every_obligation_has_french_text_and_an_official_source()
    {
        var all = await _obligations.ForAnswersAsync("QC", Answers(headcount: "n25_49", sector: "construction", payroll: "yes"));

        Assert.Equal(10, all.Count);   // 12 rules, less the action plan and liaison officer (under 20 only)
        Assert.All(all, o =>
        {
            Assert.False(string.IsNullOrWhiteSpace(o.TitleFr));
            Assert.False(string.IsNullOrWhiteSpace(o.SummaryFr));
            Assert.NotEmpty(o.Sources);
            Assert.All(o.Sources, s => Assert.Matches(
                @"^https://(www\.legisquebec\.gouv\.qc\.ca|www\.cnesst\.gouv\.qc\.ca|www\.quebec\.ca|www\.revenuquebec\.ca|www\.cai\.gouv\.qc\.ca|www\.publicationsduquebec\.gouv\.qc\.ca)/", s.UrlEn));
        });
    }

    [Fact]
    public async Task Each_Quebec_policy_template_meets_a_Quebec_obligation()   // roadmap #29
    {
        await using var connection = await Connections.OpenAsync();
        var templates = (await connection.QueryAsync<(string TemplateCode, bool HasObligation)>("""
            SELECT t.TemplateCode,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM rules.Obligation o WHERE o.JurisdictionCode = 'QC' AND o.ObligationCode = t.ObligationCode) THEN 1 ELSE 0 END AS BIT)
            FROM rules.Template t WHERE t.JurisdictionCode = 'QC' ORDER BY t.SortOrder
            """)).ToList();

        Assert.Equal(["harassment_policy", "prevention_action_plan", "prevention_program", "privacy_policy"], templates.Select(t => t.TemplateCode));
        Assert.All(templates, t => Assert.True(t.HasObligation, t.TemplateCode));
        Assert.Equal(4, await connection.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM rules.PolicyQuestion WHERE JurisdictionCode = 'QC' AND TemplateCode = 'harassment_policy'"));
    }

    [Fact]
    public async Task Quebec_posters_and_training_belong_to_Quebec_obligations()   // roadmap #30
    {
        var posters = await new Complice.Core.Posters.PosterData(Connections, _obligations).PostersAsync("QC");
        Assert.Equal(["first_aiders", "first_aid_signs", "harassment_policy_available", "pay_equity_results"], posters.Select(p => p.PosterCode));
        var courses = await new Complice.Core.Training.TrainingData(Connections).CoursesAsync("QC");
        var firstAid = Assert.Single(courses);
        Assert.Equal(("first_aid", 36), (firstAid.TrainingCode, firstAid.ValidMonths));

        await using var connection = await Connections.OpenAsync();
        var known = (await connection.QueryAsync<string>("SELECT ObligationCode FROM rules.Obligation WHERE JurisdictionCode = 'QC'")).ToHashSet();
        Assert.All(posters.Select(p => p.ObligationCode).Concat(courses.Select(c => c.ObligationCode)), code => Assert.Contains(code, known));

        // A small shop: the first aid posters and the policy, no pay equity results (that starts at 10 employees).
        var small = (await _obligations.ForAnswersAsync("QC", Answers(headcount: "n1_5"))).Select(o => o.ObligationCode).ToHashSet();
        Assert.Equal(["first_aiders", "first_aid_signs", "harassment_policy_available"],
            posters.Where(p => small.Contains(p.ObligationCode)).Select(p => p.PosterCode));
    }

    [Fact]
    public async Task Quebec_is_open_with_its_own_questions()
    {
        var questions = await new BusinessData(Connections).ListQuestionsAsync("QC");
        Assert.Equal(["all_in_province", "headcount", "sector", "unionized", "payroll_2m", "subcontractors"], questions.Select(q => q.QuestionCode));
        Assert.All(questions, q => Assert.False(string.IsNullOrWhiteSpace(q.TextFr)));
    }
}
