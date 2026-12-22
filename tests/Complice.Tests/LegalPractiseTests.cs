using System.Text.RegularExpressions;
using System.Xml.Linq;
using Complice.Core.Billing;
using Complice.Core.Data;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Legal review 2026-12-22, "Does Complice practise law? Part 1" (A and B) and "Rules that apply to Complice itself
/// (part 2)", item 2: what the rules tool says it is not, rules stated in the third person, the rule's own threshold in
/// the "why" line, and Québec invoices in French.
/// </summary>
public partial class LegalPractiseTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static string Web(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    private static readonly Dictionary<string, string> English = Texts("SharedResource.resx");
    private static readonly Dictionary<string, string> French = Texts("SharedResource.fr.resx");

    [Fact]
    public void The_result_says_what_the_list_is_not_in_both_languages()
    {
        Assert.Contains("It is not a review of your business and it is not complete", English["QuizResultLimits"]);
        Assert.Contains("A rule that is not listed may still apply to you", English["QuizResultLimits"]);
        Assert.Contains("for example those of your sector or of a collective agreement", English["QuizResultLimits"]);
        Assert.Contains("Ce n'est pas une analyse de votre entreprise et elle n'est pas complète\u00a0: d'autres règles", French["QuizResultLimits"]);
        Assert.Contains("Une règle absente de la liste peut quand même s'appliquer à vous", French["QuizResultLimits"]);
        Assert.Contains("consultez une avocate ou un avocat", French["QuizResultLimits"]);
        Assert.False(English.ContainsKey("QuizResultLimits__QC"));   // the same words on both sites
    }

    [Fact]
    public void The_limits_come_right_under_the_count_on_the_page_and_in_the_email_before_the_trial_offer()
    {
        var result = Web("Pages", "Tools", "_WhichRulesResult.cshtml");
        var count = result.IndexOf("T[\"QuizResultCount\"", StringComparison.Ordinal);
        var limits = result.IndexOf("T[\"QuizResultLimits\"]", StringComparison.Ordinal);
        var list = result.IndexOf("results.GroupBy", StringComparison.Ordinal);
        var emailOnlyOut = result.IndexOf("@if (!forEmail)", StringComparison.Ordinal);
        Assert.True(count > 0 && limits > count && limits < list, "the limits are not between the count and the list");
        Assert.True(limits < emailOnlyOut, "the limits are inside the part left out of the email");
        Assert.True(limits < result.IndexOf("T[\"QuizCtaTitle\"]", StringComparison.Ordinal), "the trial offer comes before the limits");
        // The email is this partial rendered with ForEmail (ToolResultEmailer), so the limits go out with it.
        Assert.Contains("\"/Pages/Tools/_WhichRulesResult.cshtml\"", Web("Pages", "Tools", "WhichRules.cshtml.cs"));
        Assert.Contains("[\"ForEmail\"] = true", Web("Tools", "ToolResultEmailer.cs"));
    }

    [Theory]
    [InlineData("SharedResource.resx", "Which workplace rules may apply to my business?", "Keep track of these rules in Complice")]
    [InlineData("SharedResource.fr.resx", "Quelles règles du travail peuvent s'appliquer à mon entreprise?", "Suivez ces règles dans Complice")]
    public void The_title_says_may_and_the_offer_is_no_plan(string file, string title, string offer)
    {
        var texts = Texts(file);
        Assert.Equal(title, texts["QuizTitle"]);
        Assert.Equal(offer, texts["QuizCtaTitle"]);
        Assert.DoesNotContain("task you can check off", texts["QuizCtaText"]);
        Assert.DoesNotContain("tâche à cocher", texts["QuizCtaText"]);
        Assert.Contains("@page \"/tools/which-rules-apply\"", Web("Pages", "Tools", "WhichRules.cshtml"));   // the address stays
    }

    [Theory]
    [InlineData("SharedResource.resx")]
    [InlineData("SharedResource.fr.resx")]
    public void Marketing_never_says_complice_fills_in_the_policies_nor_states_your_obligations_as_fact(string file)
    {
        var texts = Texts(file);
        foreach (var key in new[] { "HomeLead", "PrBetterComplice", "PrFree", "UgBillingNote2", "BillingTrialHint", "BillingFreeHint", "UgDashboardStep4", "UgDashboardShot2" })
        {
            var text = texts[key].Replace('\u00a0', ' ');
            foreach (var banned in new[] { "filled in from your answers", "remplies à partir de vos réponses", "obligations list", "liste d'obligations",
                         "list of obligations for your business", "liste des obligations de votre entreprise", "your HR obligations", "vos obligations RH" })
                Assert.DoesNotContain(banned, text);
        }
        Assert.Contains(file.Contains(".fr.") ? "que vous remplissez avec vos propres réponses" : "templates you complete with your own answers", texts["HomeLead"]);
        Assert.DoesNotContain(file.Contains(".fr.") ? "obligatoires" : "Required", texts["GuideGroup_policies"]);
    }

    [Fact]
    public void The_privacy_policy_says_the_rules_that_may_apply()
    {
        Assert.Contains("show the rules that may apply to your business", Web("Pages", "Legal", "_PrivacyEn.cshtml"));
        Assert.Contains("afficher les règles qui peuvent s'appliquer à votre entreprise", Web("Pages", "Legal", "_PrivacyFr.cshtml"));
    }

    [Fact]
    public void The_why_line_gives_the_rule_threshold_or_asks_to_check_it()
    {
        var why = Web("Pages", "Shared", "_ObligationWhy.cshtml");
        Assert.Contains("\"ObligationThreshold_\" + Model.ObligationCode", why);
        Assert.Contains("T[\"ObligationWhyCheckThreshold\"]", why);
        Assert.Equal("the rule's threshold: {0}", English["ObligationWhyThreshold"]);
        Assert.Equal("seuil de la règle\u00a0: {0}", French["ObligationWhyThreshold"]);
        // Québec health and safety rules count per establishment.
        Assert.EndsWith("in an establishment", English["ObligationThreshold_prevention_program__QC"]);
        Assert.EndsWith("dans un établissement", French["ObligationThreshold_hs_committee__QC"]);
    }

    [Fact]
    public async Task Every_rule_counted_by_headcount_has_its_threshold_in_both_languages()
    {
        await using var connection = await Connections.OpenAsync();
        var rules = await connection.QueryAsync<(string JurisdictionCode, string ObligationCode)>("""
            SELECT DISTINCT o.JurisdictionCode, o.ObligationCode FROM rules.ObligationCondition c
            JOIN rules.Obligation o ON o.ObligationId = c.ObligationId WHERE c.QuestionCode = 'headcount'
            """);
        Assert.NotEmpty(rules);
        foreach (var (jurisdiction, code) in rules)
        {
            var key = "ObligationThreshold_" + code + (jurisdiction == "ON" ? "" : "__" + jurisdiction);
            Assert.True(English.ContainsKey(key) && French.ContainsKey(key), $"no threshold text {key}");
        }
    }

    [GeneratedRegex(@"^(Have|Set up|Provide|Register|Write|Post|Give|Assess|Develop|Keep|If you|If your|In an establishment with \d+ workers or (fewer|more), (have|set up))\b")]
    private static partial Regex OrderEn();

    [GeneratedRegex(@"\b(Ayez|ayez|Formez|formez|Fournissez|Inscrivez-vous|Rédigez|rédigez|Affichez|Remettez|Évaluez|Élaborez|élaborez|Conservez|Tenez|Publiez|Réévaluez|Révisez|révisez|réalisez|assurez-vous|déposez|consacrez|Si vous|si vous employez)\b")]
    private static partial Regex OrderFr();

    [Fact]
    public async Task Rule_summaries_in_force_state_the_rule_rather_than_order_the_reader()
    {
        await using var connection = await Connections.OpenAsync();
        var rows = await connection.QueryAsync<(string JurisdictionCode, string ObligationCode, string SummaryEn, string SummaryFr)>("""
            SELECT JurisdictionCode, ObligationCode, SummaryEn, SummaryFr FROM rules.Obligation
            WHERE EffectiveTo IS NULL OR EffectiveTo > CAST(GETDATE() AS DATE)
            """);
        foreach (var (jurisdiction, code, en, fr) in rows)
        {
            Assert.False(OrderEn().IsMatch(en), $"{jurisdiction} {code}: {en}");
            Assert.False(OrderFr().IsMatch(fr), $"{jurisdiction} {code}: {fr}");
        }
        var plan = rows.Single(r => r.JurisdictionCode == "QC" && r.ObligationCode == "prevention_action_plan");
        Assert.StartsWith("The law requires an establishment with 19 workers or fewer to have a written action plan", plan.SummaryEn);
        Assert.StartsWith("La loi exige qu'un établissement de 19 travailleuses et travailleurs ou moins ait un plan d'action écrit", plan.SummaryFr);
    }

    [Fact]
    public async Task The_sector_and_union_questions_say_what_the_list_leaves_out()
    {
        await using var connection = await Connections.OpenAsync();
        var whys = (await connection.QueryAsync<(string JurisdictionCode, string QuestionCode, string WhyEn, string WhyFr)>(
            "SELECT JurisdictionCode, QuestionCode, WhyEn, WhyFr FROM rules.ProfileQuestion WHERE QuestionCode IN ('sector', 'unionized')")).ToList();
        Assert.Equal(4, whys.Count);
        Assert.Contains("Complice does not list them yet", whys.Single(w => w is { JurisdictionCode: "QC", QuestionCode: "sector" }).WhyEn);
        Assert.Contains("Complice ne les présente pas encore", whys.Single(w => w is { JurisdictionCode: "QC", QuestionCode: "sector" }).WhyFr);
        Assert.Contains("Complice lists only a few of them", whys.Single(w => w is { JurisdictionCode: "ON", QuestionCode: "sector" }).WhyEn);
        Assert.All(whys.Where(w => w.QuestionCode == "unionized"), w =>
        {
            Assert.Contains("Complice does not take collective agreements into account", w.WhyEn);
            Assert.Contains("Complice ne tient pas compte des conventions collectives", w.WhyFr);
        });
    }

    [Theory]
    [InlineData("QC", "en", "fr-CA")]   // Charter of the French language, s. 57: whatever the page language
    [InlineData("QC", "fr", "fr-CA")]
    [InlineData("ON", "en", "en-CA")]
    [InlineData("ON", "fr", "fr-CA")]
    public void Quebec_invoices_and_receipts_are_in_french(string jurisdiction, string language, string locale) =>
        Assert.Equal(locale, InvoiceLanguage.Locale(jurisdiction, language));

    [Fact]
    public void Every_stripe_customer_gets_its_invoice_language_from_the_province()
    {
        var stripe = Web("Billing", "StripeBilling.cs");
        Assert.DoesNotContain("PreferredLocales = [language == \"fr\"", stripe);
        Assert.Equal(3, Regex.Matches(stripe, @"PreferredLocales = \[InvoiceLanguage\.Locale\(jurisdictionCode, language\)\]").Count);   // two new customers, one update
        Assert.Equal(3, Regex.Matches(stripe, @"await CustomerIdAsync\(").Count);   // subscription, practice, one-time purchase
    }
}
