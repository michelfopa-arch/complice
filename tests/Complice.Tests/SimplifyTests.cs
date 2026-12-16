using System.Xml.Linq;

namespace Complice.Tests;

/// <summary>
/// Sally's simplification review before the pilots (docs/design/simplify-2026-12-16.md): the bugs B1 to B8 and the
/// ranked changes that live in the pages and their texts.
/// </summary>
public class SimplifyTests
{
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

    /// <summary>B1: Razor writes a data-* attribute even when its value is null, so a conditional marker must go
    /// through the scroll-on-load / focus-on-load tag helper; otherwise every element is marked and the sign page
    /// opens at the quiz.</summary>
    [Fact]
    public void B1_no_page_writes_an_on_load_marker_with_a_null_value()
    {
        var pages = Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Web", "Pages"), "*.cshtml", SearchOption.AllDirectories);
        var pattern = new System.Text.RegularExpressions.Regex("data-[a-z-]+-on-load=\"@");
        foreach (var page in pages) Assert.False(pattern.IsMatch(File.ReadAllText(page)), Path.GetFileName(page));
        var sign = Web("Pages", "Sign.cshtml");
        Assert.Contains("id=\"quiz\" scroll-on-load=\"@(Model.FocusOn == \"quiz\")\"", sign);
        var helper = Web("TagHelpers", "OnLoadTagHelper.cs");
        Assert.Contains("if (ScrollOnLoad)", helper);
        Assert.Contains("if (FocusOnLoad)", helper);
    }

    /// <summary>B2: every section a quiz hint points to ("See "X"" / « Voir « X » ») is a heading of the newest
    /// version of that policy, in the same language.</summary>
    [Theory]
    [InlineData("PolicyQuestionsOntario.sql", "")]
    [InlineData("PolicyQuestionsQuebec.sql", "qc-")]
    public void B2_quiz_hints_point_to_headings_of_the_newest_policy_version(string seed, string prefix)
    {
        var database = Path.Combine(Root(), "src", "Complice.Database");
        var folders = Directory.GetDirectories(Path.Combine(database, "LawChanges"))
            .Select(path => (path, match: System.Text.RegularExpressions.Regex.Match(Path.GetFileName(path), @"^\d{4}-\d{2}-\d{2}-template-(.+)-(\d{4})\.(\d+)$")))
            .Where(f => f.match.Success)
            .ToList();
        string Newest(string code, string language)
        {
            var folder = folders.Where(f => f.match.Groups[1].Value == prefix + code)
                .OrderBy(f => int.Parse(f.match.Groups[2].Value)).ThenBy(f => int.Parse(f.match.Groups[3].Value)).Last().path;
            return File.ReadAllText(Path.Combine(folder, $"body.{language}.md"));
        }
        static HashSet<string> Headings(string body) =>
            body.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.StartsWith('#')).Select(l => l.TrimStart('#').Trim()).ToHashSet();

        var code = "";
        var checkedHints = 0;
        foreach (var raw in File.ReadAllLines(Path.Combine(database, "Seed", seed)))
        {
            var line = raw.Trim().Replace("''", "'");
            var start = System.Text.RegularExpressions.Regex.Match(line, @"^\('([a-z_]+)', '[a-z_]+', \d+,$");
            if (start.Success) { code = start.Groups[1].Value; continue; }
            if (line.StartsWith("N'See ", StringComparison.Ordinal))
            {
                var hint = line[..line.IndexOf(':')];
                foreach (System.Text.RegularExpressions.Match quoted in System.Text.RegularExpressions.Regex.Matches(hint, "\"([^\"]+)\""))
                {
                    Assert.Contains(quoted.Groups[1].Value, Headings(Newest(code, "en")));
                    checkedHints++;
                }
            }
            else if (line.StartsWith("N'Voir ", StringComparison.Ordinal))
            {
                var hint = line[..line.IndexOf(" :", StringComparison.Ordinal)];
                foreach (System.Text.RegularExpressions.Match quoted in System.Text.RegularExpressions.Regex.Matches(hint, "« (.+?) »"))
                {
                    Assert.Contains(quoted.Groups[1].Value, Headings(Newest(code, "fr")));
                    checkedHints++;
                }
            }
        }
        Assert.True(checkedHints >= 8, $"{checkedHints} hints checked");
    }

    /// <summary>B3: a link with one policy says "See your policy", not "See the 1 policies".</summary>
    [Fact]
    public void B3_one_policy_is_not_counted_in_the_plural()
    {
        Assert.Contains("all.Count == 1 ? T[\"SignListTitleOne\"] : T[\"SignListTitle\", all.Count]", Web("Pages", "Sign.cshtml"));
        Assert.Equal("See your policy", English["SignListTitleOne"]);
        Assert.Equal("Voir votre politique", French["SignListTitleOne"]);
    }

    /// <summary>B4: once a policy is adopted, the signatures tile says nobody is there to sign, not "No policy adopted yet".</summary>
    [Fact]
    public void B4_the_signatures_tile_knows_a_policy_is_adopted()
    {
        var page = Web("Pages", "App", "Index.cshtml");
        Assert.True(page.IndexOf("Model.AdoptedPolicies > 0", StringComparison.Ordinal) < page.IndexOf("T[\"SignaturesKpiNone\"]", StringComparison.Ordinal));
        Assert.Contains("T[\"SignaturesKpiNoStaff\"]", page);
        Assert.Contains("AdoptedPolicies = adopted.Count;", Web("Pages", "App", "Index.cshtml.cs"));
        Assert.Equal("No employees yet", English["SignaturesKpiNoStaff"]);
    }

    /// <summary>B5: the subcontractors note does not point to links "above" that an empty page does not show.</summary>
    [Fact]
    public void B5_the_subcontractors_note_points_to_each_document_link()
    {
        Assert.DoesNotContain("above", English["SubToolsNote"]);
        Assert.DoesNotContain("ci-dessus", French["SubToolsNote"]);
        Assert.Contains("linked with each document", English["SubToolsNote"]);
        Assert.Contains("exige : consultez", French["SubToolsNote"]);
    }
}
