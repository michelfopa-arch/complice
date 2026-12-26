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

/// <summary>
/// QA-001: the Québec site never shows a text that names Ontario. A text that names Ontario needs a "__QC" sibling (the
/// ProvinceLocalizer uses it on the Québec site), unless it is shown only on the Ontario site (listed below with where).
/// </summary>
public class ProvinceWordingTests
{
    private static readonly System.Text.RegularExpressions.Regex Ontario = new(@"Ontario|ontarien");

    /// <summary>Texts shown only on the Ontario site: the job posting checker and the Ontario calculators answer NotFound
    /// outside Ontario, the home page shows HomeJobCheck only for "ON", NewHirePackEmail uses PackEmailRightsTextQuebec for
    /// Québec, and ToolComparison lists the PrGovSourceOn* sources for Ontario only.</summary>
    private static readonly HashSet<string> OntarioOnly =
    [
        "JobCheckTitle", "JobCheckMetaDescription", "JobCheckIntro", "JobCheckSummaryNone", "JobCheck_pay_Problem",
        "JobCheckRulesTitle", "JobCheckExcluded", "JobCheckCtaText", "HomeJobCheck",
        "TermTitle", "TermDescription", "TermIntro", "TermRulesTitle",
        "VacTitle", "VacDescription", "VacIntro", "VacRulesTitle",
        "HolTitle", "HolDescription", "HolIntro", "HolPickHoliday", "HolRulesTitle",
        "PackEmailPosterText", "PrGovSourceOnHarassment", "PrGovSourceOnTraining",
        // NH-03, NH-04: the Ontario poster step on the person's page, the printed set and the signing page (Ontario businesses only).
        "NewHireStepHint_esa_poster", "PersonSheetPoster", "SignRightsText",
        // Roadmap 103: the "Your rights" step of a new hire's checklist in Ontario (Québec has its own text, SignRightsTextQuebec).
        "PackRightsWhy",
        // The other-province page: names the business's own province, on purpose, on either site (ProvinceSite).
        "OtherProvinceTitle_ON",
        // Roadmap #121: the job posting builder and its dashboard card, shown only to Ontario businesses (the page answers 404 to others).
        "JobPostIntro", "JobPostChecklistTitle", "JobPostExcluded", "DashJobPostHint",
    ];

    private static string Resources()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, "src", "Complice.Web", "Resources");
    }

    private static Dictionary<string, string> Read(string file) =>
        XDocument.Load(Path.Combine(Resources(), file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    [Theory]
    [InlineData("SharedResource.resx")]
    [InlineData("SharedResource.fr.resx")]
    public void A_text_naming_Ontario_has_a_Quebec_version_or_is_shown_only_in_Ontario(string file)
    {
        var texts = Read(file);
        var missing = texts
            .Where(kv => !kv.Key.Contains("__") && Ontario.IsMatch(kv.Value))
            .Where(kv => !texts.ContainsKey(kv.Key + "__QC"))
            .Where(kv => !OntarioOnly.Contains(kv.Key))
            .Select(kv => kv.Key)
            .ToList();
        Assert.True(missing.Count == 0, $"Texts naming Ontario without a __QC version in {file}: {string.Join(", ", missing)}");

        var quebecNamingOntario = texts.Where(kv => kv.Key.EndsWith("__QC", StringComparison.Ordinal) && Ontario.IsMatch(kv.Value))
            .Select(kv => kv.Key).ToList();
        Assert.True(quebecNamingOntario.Count == 0, $"Québec texts naming Ontario in {file}: {string.Join(", ", quebecNamingOntario)}");
    }

    [Theory]
    [InlineData("SharedResource.resx", "Québec law updates")]
    [InlineData("SharedResource.fr.resx", "droit québécois")]
    public void The_newsletter_box_under_a_result_names_Quebec_on_the_Quebec_site(string file, string quebec)
    {
        var texts = Read(file);
        Assert.Contains(quebec, texts["ToolEmailNewsletter__QC"]);
        Assert.Matches(Ontario, texts["ToolEmailNewsletter"]);
    }

    /// <summary>QA-015: the result email does not say "no other emails" to someone who just asked for the law updates.</summary>
    [Theory]
    [InlineData("SharedResource.resx", "not get other emails")]
    [InlineData("SharedResource.fr.resx", "pas d'autres courriels")]
    public void The_result_email_footer_agrees_with_the_newsletter_box(string file, string noOther)
    {
        var texts = Read(file);
        Assert.Contains(noOther, texts["ToolEmailWhy"]);
        Assert.DoesNotContain(noOther, texts["ToolEmailWhyNewsletter"]);
        Assert.Matches("confirm", texts["ToolEmailWhyNewsletter"]);
        var emailer = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Resources())!, "Tools", "ToolResultEmailer.cs"));
        Assert.Contains("newsletterOptIn ? \"ToolEmailWhyNewsletter\" : \"ToolEmailWhy\"", emailer);
    }
}
