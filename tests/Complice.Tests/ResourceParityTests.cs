using System.Xml.Linq;

namespace Complice.Tests;

/// <summary>Every interface text exists in both English and French (AD-15).</summary>
public class ResourceParityTests
{
    private static string ResourcesFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "Complice.Web", "Resources");
    }

    private static Dictionary<string, string> Read(string file) =>
        XDocument.Load(Path.Combine(ResourcesFolder(), file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    [Fact]
    public void English_and_French_have_the_same_keys()
    {
        var en = Read("SharedResource.resx");
        var fr = Read("SharedResource.fr.resx");

        Assert.Empty(en.Keys.Except(fr.Keys));
        Assert.Empty(fr.Keys.Except(en.Keys));
    }

    [Fact]
    public void No_text_is_empty()
    {
        Assert.DoesNotContain(Read("SharedResource.resx"), kv => string.IsNullOrWhiteSpace(kv.Value));
        Assert.DoesNotContain(Read("SharedResource.fr.resx"), kv => string.IsNullOrWhiteSpace(kv.Value));
    }

    [Fact]
    public void French_accents_are_not_corrupted()
    {
        // "Ã" followed by another character is what UTF-8 accents look like when read with the wrong encoding.
        Assert.DoesNotContain(Read("SharedResource.fr.resx"), kv => kv.Value.Contains('Ã') || kv.Value.Contains("â€"));
        Assert.Contains(Read("SharedResource.fr.resx"), kv => kv.Value.Contains('é'));
    }

    /// <summary>
    /// French typography per the OQLF spacing table (vitrinelinguistique.oqlf.gouv.qc.ca/22039): a non-breaking space
    /// before ":", "$", "%" and "»", after "«" and between thousands; no space before ";", "?" and "!".
    /// docs/qa/french-review-2026-12.md has the rules.
    /// </summary>
    [Fact]
    public void French_typography_uses_non_breaking_spaces()
    {
        var rules = new (string Pattern, string Why)[]
        {
            (@" :", "non-breaking space (U+00A0) before \":\""),
            (@"« | »", "non-breaking spaces inside « guillemets »"),
            (@"[\d}] [$%]", "non-breaking space before \"$\" and \"%\""),
            (@"\d \d{3}(?!\d)", "non-breaking space between thousands"),
            (@"\S\s[;?!](\s|$)", "no space before \";\", \"?\" or \"!\""),
        };
        var problems = Read("SharedResource.fr.resx")
            .SelectMany(kv => rules.Where(r => System.Text.RegularExpressions.Regex.IsMatch(kv.Value, r.Pattern))
                .Select(r => $"{kv.Key}: {r.Why}"))
            .ToList();
        Assert.True(problems.Count == 0, "French typography:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Pages_have_no_corrupted_characters()
    {
        // The same check over the page markup and both resource files: "Â·" once reached the dashboard (roadmap #22).
        var web = Path.GetDirectoryName(ResourcesFolder())!;
        var files = Directory.GetFiles(Path.Combine(web, "Pages"), "*.cshtml", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(ResourcesFolder(), "*.resx"));
        var corrupted = files.Where(f => File.ReadAllText(f) is var text && (text.Contains('Ã') || text.Contains('Â') || text.Contains("â€")))
            .Select(Path.GetFileName);
        Assert.Empty(corrupted);
    }

    [Fact]
    public void Placeholders_match_between_languages()
    {
        var en = Read("SharedResource.resx");
        var fr = Read("SharedResource.fr.resx");
        foreach (var (key, english) in en)
        {
            Assert.True(english.Contains("{0}") == fr[key].Contains("{0}"), $"Placeholder mismatch for '{key}'.");
        }
    }
}
