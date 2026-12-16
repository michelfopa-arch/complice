using System.Text.RegularExpressions;

namespace Complice.Tests;

/// <summary>
/// Québec content never comes from the Ontario domain (CLAUDE.md): the Québec guides and the Québec seed data
/// (templates, rules, posters, training, policy questions) cite no Ontario source, and no Québec guide names Ontario. The browser path step
/// "Québec site: no Ontario law or source on the public pages" checks the pages themselves.
/// </summary>
public class QuebecSourcesTests
{
    private static readonly Regex OntarioUrl = new(@"ontario\.ca|e-laws|wsib\.ca|wsib\.on\.ca|labour\.gov\.on\.ca", RegexOptions.IgnoreCase);

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    public static TheoryData<string> QuebecFiles()
    {
        var root = Root();
        var data = new TheoryData<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src", "Complice.Core", "Guides", "Content"), "quebec-*.json")
            .Concat(Directory.GetFiles(Path.Combine(root, "src", "Complice.Database", "Seed"), "*Quebec.sql")))
            data.Add(Path.GetRelativePath(root, file));
        return data;
    }

    [Theory]
    [MemberData(nameof(QuebecFiles))]
    public void Cites_no_ontario_source(string file)
    {
        var lines = File.ReadAllLines(Path.Combine(Root(), file))
            .Select((line, i) => (line, number: i + 1))
            .Where(l => OntarioUrl.IsMatch(l.line))
            .Select(l => $"line {l.number}: {OntarioUrl.Match(l.line).Value}")
            .ToList();
        Assert.True(lines.Count == 0, $"{file} cites an Ontario source:\n{string.Join("\n", lines)}");
    }

    [Fact]
    public void No_quebec_guide_names_ontario()
    {
        // Director decision 2026-12-16: no exception, not even a comparison ("no severance pay like Ontario's" was removed).
        var ontario = new Regex(@"\bOntario\b|Employment Standards Act|\bESA\b|\bWSIB\b|\bCSPAAT\b|normes d['’]emploi");
        var named = Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Core", "Guides", "Content"), "quebec-*.json")
            .Where(f => ontario.IsMatch(File.ReadAllText(f))).Select(Path.GetFileName).ToList();
        Assert.True(named.Count == 0, $"Québec guides that name Ontario: {string.Join(", ", named)}");
    }

    [Theory]
    [InlineData("_HelpEn.cshtml", "https://www.cnesst.gouv.qc.ca/en/working-conditions")]
    [InlineData("_HelpFr.cshtml", "https://www.cnesst.gouv.qc.ca/fr/conditions-travail")]
    public void The_help_page_links_the_cnesst_on_the_quebec_site_and_ontario_only_on_the_ontario_site(string file, string cnesst)
    {
        // Owner report 2026-12-16: the Québec help page linked Ontario's Employment Standards Act.
        var text = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", file));
        Assert.Contains("var qc = RequestJurisdiction.Get(Context) == \"QC\";", text);
        var ifQc = text.IndexOf("@if (qc)", StringComparison.Ordinal);
        var elseAt = text.IndexOf("else", ifQc, StringComparison.Ordinal);
        Assert.True(ifQc > 0 && text.IndexOf(cnesst, StringComparison.Ordinal) is var at && at > ifQc && at < elseAt, "the CNESST link is not the Québec branch");
        foreach (Match m in OntarioUrl.Matches(text)) Assert.True(m.Index > elseAt, "an Ontario link shows outside the Ontario branch");
        Assert.DoesNotContain("which Ontario workplace rules", text);
        Assert.DoesNotContain("règles du travail de l'Ontario peuvent", text);
    }

    [Fact]
    public void Every_quebec_guide_and_the_quebec_templates_are_checked()
    {
        var files = QuebecFiles().Cast<object[]>().Select(row => (string)row[0]).ToList();
        Assert.True(files.Count(f => f.EndsWith(".json", StringComparison.Ordinal)) >= 25, "fewer than 25 Québec guides found");
        Assert.Contains(files, f => f.EndsWith("TemplatesQuebec.sql", StringComparison.Ordinal));
        Assert.Contains(files, f => f.EndsWith("ObligationsQuebec.sql", StringComparison.Ordinal));
    }
}
