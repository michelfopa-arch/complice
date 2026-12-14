using System.Text.RegularExpressions;
using System.Xml.Linq;
using Complice.Core.Data;
using Complice.Core.Guides;
using Complice.Core.Rules;

namespace Complice.Tests;

/// <summary>
/// Links between guides, tools and rules (roadmap #62) and the rules quiz as the main call to action (roadmap #60).
/// Every link points to a page that exists on the same province's site: a Québec page never links to Ontario pages.
/// </summary>
public partial class RelatedLinksTests
{
    private static readonly GuideLibrary Library = new();
    private static readonly string[] Provinces = ["ON", "QC"];

    private static string WebRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "Complice.Web");
    }

    private static string Page(string page) => Path.Combine(WebRoot(), "Pages", page.TrimStart('/').Replace('/', Path.DirectorySeparatorChar) + ".cshtml");

    [Fact]
    public void Every_tool_is_a_page_of_its_province_with_its_titles_in_both_languages()
    {
        var keys = new[] { "SharedResource.resx", "SharedResource.fr.resx" }
            .Select(f => XDocument.Load(Path.Combine(WebRoot(), "Resources", f)).Root!.Elements("data").Select(d => (string)d.Attribute("name")!).ToHashSet())
            .ToList();
        Assert.Equal(PublicTools.All.Count, PublicTools.All.Select(t => t.Page).Distinct().Count());
        foreach (var tool in PublicTools.All)
        {
            Assert.True(File.Exists(Page(tool.Page)), $"{tool.Page}: no page");
            Assert.All(keys, k => Assert.Contains(tool.TitleKey, k));
            Assert.All(keys, k => Assert.Contains(tool.IntroKey, k));

            // The page answers only on its province's site (404 elsewhere), the same province as in PublicTools.
            var model = File.ReadAllText(Page(tool.Page) + ".cs");
            var guard = Regex.Match(model, @"RequestJurisdiction\.Get\(HttpContext\) [!=]= ""(ON|QC)""");
            Assert.Equal(tool.Jurisdiction, guard.Success ? guard.Groups[1].Value : null);
        }
        Assert.Equal(PublicTools.Quiz, PublicTools.All[0].Page);
        Assert.Null(PublicTools.All[0].Jurisdiction);
    }

    [Fact]
    public void Each_province_lists_only_its_own_tools()
    {
        Assert.All(PublicTools.For("QC"), t => Assert.NotEqual("ON", t.Jurisdiction));
        Assert.All(PublicTools.For("ON"), t => Assert.NotEqual("QC", t.Jurisdiction));
        Assert.Contains(PublicTools.For("QC"), t => t.Page == "/Tools/QuebecVacationPay");
        Assert.DoesNotContain(PublicTools.For("QC"), t => t.Page == "/Tools/JobPostingChecker");
        Assert.Equal([PublicTools.Quiz], PublicTools.For("BC").Select(t => t.Page));
        Assert.Empty(PublicTools.ForObligation("QC", "job_postings"));
        Assert.Equal(["/Tools/JobPostingChecker"], PublicTools.ForObligation("ON", "ai_disclosure").Select(t => t.Page));
    }

    [Fact]
    public void Every_tool_a_guide_names_exists_on_the_guide_province_site()
    {
        foreach (var guide in Library.All)
        {
            var tools = guide.Tools ?? [];
            Assert.Equal(tools.Count, tools.Distinct().Count());
            foreach (var page in tools)
            {
                var tool = PublicTools.Find(page);
                Assert.True(tool is not null, $"{guide.Slug}: unknown tool {page}");
                Assert.True(tool!.Jurisdiction == guide.Jurisdiction, $"{guide.Slug} ({guide.Jurisdiction}) links to {page} of {tool.Jurisdiction ?? "every site"}");
            }
            Assert.Equal(tools, guide.RelatedTools.Select(t => t.Page));

            // The guide's next step, when it is a tool, is a tool of its own province and is in its related tools.
            if (PublicTools.Find(guide.Next.Page) is { } next)
            {
                Assert.True(next.IsOn(guide.Jurisdiction), $"{guide.Slug} ({guide.Jurisdiction}): next step {next.Page} is of {next.Jurisdiction}");
                if (next.Page != PublicTools.Quiz) Assert.Contains(next.Page, tools);
            }
        }
    }

    [Fact]
    public void Every_tool_links_back_to_at_least_one_guide_of_its_province()
    {
        foreach (var tool in PublicTools.All.Where(t => t.Page != PublicTools.Quiz))
        {
            var guides = Library.ForTool(tool.Jurisdiction!, tool.Page);
            Assert.True(guides.Count > 0, $"{tool.Page}: no guide links to it");
            Assert.All(guides, g => Assert.Equal(tool.Jurisdiction, g.Jurisdiction));
        }
        Assert.Contains("vacation-pay", Library.ForTool("ON", "/Tools/VacationPay").Select(g => g.Slug));
        Assert.Contains("quebec-vacation-pay", Library.ForTool("QC", "/Tools/QuebecVacationPay").Select(g => g.Slug));
        Assert.Empty(Library.ForTool("QC", "/Tools/VacationPay"));
        Assert.Empty(Library.ForTool("ON", "/Tools/QuebecVacationPay"));
    }

    [Fact]
    public void A_guide_shown_on_the_other_province_site_has_no_related_links()
    {
        var ontario = Library.Find("vacation-pay")!;
        Assert.Same(RelatedLinks.None, RelatedLinks.ForGuide(Library, "QC", [], ontario));
        Assert.Same(RelatedLinks.None, RelatedLinks.ForTool(Library, "QC", [], "/Tools/VacationPay"));
        Assert.Same(RelatedLinks.None, RelatedLinks.ForTool(Library, "ON", [], "/Tools/QuebecHolidayPay"));
        Assert.Same(RelatedLinks.None, RelatedLinks.ForObligation(Library, "ON", [], "francization"));
    }

    [Fact]
    public void The_public_pages_make_the_rules_quiz_the_main_call_to_action()
    {
        var home = File.ReadAllText(Path.Combine(WebRoot(), "Pages", "Index.cshtml"));
        var primary = Regex.Matches(home, @"<a class=""btn[^""]*bg-brand""[^>]*asp-page=""([^""]+)""").Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(["/Tools/WhichRules"], primary);
        Assert.Contains(@"asp-page=""/Account/SignIn""", home);   // the free trial stays one click away

        var guide = File.ReadAllText(Path.Combine(WebRoot(), "Pages", "Guides", "Detail.cshtml"));
        Assert.Contains(@"<partial name=""_QuizCta""", guide);
        Assert.DoesNotContain("bg-brand\" asp-page=\"@guide.Next.Page\"", guide);   // the guide's own next step is secondary
        Assert.Contains(@"Component.InvokeAsync(""Related""", guide);

        var cta = File.ReadAllText(Path.Combine(WebRoot(), "Pages", "Shared", "_QuizCta.cshtml"));
        Assert.Matches(@"bg-brand"" asp-page=""/Tools/WhichRules""", cta);
        Assert.Contains(@"asp-page=""/Account/SignIn""", cta);

        // The quiz's result leads to the free trial with the answers.
        var result = File.ReadAllText(Path.Combine(WebRoot(), "Pages", "Tools", "_WhichRulesResult.cshtml"));
        Assert.Contains(@"asp-page=""/Account/SignIn""", result);
        Assert.Contains("asp-route-returnUrl=\"@Model.SetupUrl\"", result);

        // Every tool's page and the rule pages show the Related block.
        foreach (var tool in PublicTools.All.Where(t => t.Page != PublicTools.Quiz))
            Assert.Contains($@"Component.InvokeAsync(""Related"", new {{ tool = ""{tool.Page}"" }})", File.ReadAllText(Page(tool.Page)));
        Assert.Contains(@"Component.InvokeAsync(""Related""", File.ReadAllText(Page("/Obligations/Detail")));
    }
}

/// <summary>The Related blocks against each province's rules in the database: every link exists on the same site.</summary>
public class RelatedLinksRuleTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    [Fact]
    public async Task Every_rule_a_tool_checks_exists_in_its_province()
    {
        foreach (var tool in PublicTools.All.Where(t => t.Obligations.Count > 0))
        {
            var rules = await new ObligationData(Connections).PublicListAsync(tool.Jurisdiction!);
            Assert.All(tool.Obligations, code => Assert.True(rules.Any(o => o.ObligationCode == code), $"{tool.Page}: unknown rule {code}"));
        }
    }

    [Theory]
    [InlineData("ON")]
    [InlineData("QC")]
    public async Task Every_related_link_of_a_province_points_to_a_page_of_that_province(string province)
    {
        var library = new GuideLibrary();
        var rules = await new ObligationData(Connections).PublicListAsync(province);
        var blocks = library.For(province).Select(g => (g.Slug, RelatedLinks.ForGuide(library, province, rules, g)))
            .Concat(PublicTools.For(province).Select(t => (t.Page, RelatedLinks.ForTool(library, province, rules, t.Page))))
            .Concat(rules.Select(r => (r.Slug, RelatedLinks.ForObligation(library, province, rules, r.ObligationCode))))
            .ToList();

        foreach (var (page, links) in blocks)
        {
            Assert.All(links.Guides, g => Assert.True(library.Find(g.Slug, province) is not null, $"{page} links to the guide {g.Slug} of {g.Jurisdiction}"));
            Assert.All(links.Tools, t => Assert.True(t.IsOn(province), $"{page} links to the tool {t.Page} of {t.Jurisdiction}"));
            Assert.All(links.Rules, r => Assert.Contains(r, rules));
        }

        // Each guide reaches at least one tool or rule, and the links go both ways.
        foreach (var guide in library.For(province))
        {
            var links = RelatedLinks.ForGuide(library, province, rules, guide);
            Assert.True(links.Tools.Count + links.Rules.Count > 0 || guide.Next.Page == PublicTools.Quiz,
                $"{guide.Slug}: no related tool or rule and no quiz as next step");
            foreach (var tool in links.Tools)
                Assert.Contains(guide, RelatedLinks.ForTool(library, province, rules, tool.Page).Guides);
            foreach (var rule in links.Rules)
                Assert.Contains(guide, RelatedLinks.ForObligation(library, province, rules, rule.ObligationCode).Guides);
        }
    }

    [Fact]
    public async Task The_job_posting_rule_links_to_the_checker_and_its_guides()
    {
        var library = new GuideLibrary();
        var rules = await new ObligationData(Connections).PublicListAsync("ON");
        var links = RelatedLinks.ForObligation(library, "ON", rules, "job_postings");
        Assert.Equal(["/Tools/JobPostingChecker"], links.Tools.Select(t => t.Page));
        Assert.Contains("ontario-job-posting-rules", links.Guides.Select(g => g.Slug));
        Assert.DoesNotContain(links.Rules, r => r.ObligationCode == "job_postings");

        var checker = RelatedLinks.ForTool(library, "ON", rules, "/Tools/JobPostingChecker");
        Assert.Equal(["job_postings", "ai_disclosure"], checker.Rules.Select(r => r.ObligationCode));
    }
}
