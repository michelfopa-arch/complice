using System.Text.RegularExpressions;

namespace Complice.Tests;

/// <summary>
/// Quality loop, round 1 (docs/qa/qa-report-loop-round1-2026-12-16.md): the bugs found by the bug hunter that live in
/// the pages and scripts. The database ones are in DatabaseTests.
/// </summary>
public class QaLoopRound1Tests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static string Web(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    private static IEnumerable<(string Name, string Text)> Pages() =>
        Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Web", "Pages"), "*.cshtml", SearchOption.AllDirectories)
            .Select(p => (Path.GetFileName(p), File.ReadAllText(p)));

    /// <summary>LR1-01: a file over its limit is refused in the page, before it is sent: every file field says its
    /// limit and its message, and the script stops the form.</summary>
    [Fact]
    public void LR1_01_every_file_field_has_its_limit_and_its_message()
    {
        var fields = Pages().SelectMany(p => Regex.Matches(p.Text, "<input[^>]*type=\"file\"[^>]*>").Select(m => (p.Name, Tag: m.Value))).ToList();
        Assert.True(fields.Count >= 8, $"{fields.Count} file fields");
        foreach (var (name, tag) in fields)
        {
            Assert.Matches("data-max-bytes=\"@[^\"]*MaxBytes\"", tag);
            Assert.Matches("data-too-large=\"@T\\[", tag);
            Assert.True(tag.Contains("data-max-bytes"), name);
        }
        var script = Web("wwwroot", "js", "page.js");
        Assert.Contains("input[type=file][data-max-bytes]", script);
        Assert.Contains("event.preventDefault()", script);
    }
}
