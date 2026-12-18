using System.Text.RegularExpressions;
using System.Xml.Linq;
using Complice.Core.Guides;
using Complice.Core.News;
using Complice.Core.Seo;

namespace Complice.Tests;

/// <summary>
/// The user guide (customer education): one page a task in both languages on both province sites, each with its
/// screenshots, a "?" link on every signed-in page that opens a page that exists, the app's real button labels,
/// no Ontario wording on the Québec site, and every page in both provinces' sitemaps.
/// </summary>
public partial class UserGuideTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "Complice.Web");
    }

    private static readonly Dictionary<string, Dictionary<string, string>> Texts = new()
    {
        ["en"] = Read("SharedResource.resx"),
        ["fr"] = Read("SharedResource.fr.resx"),
    };

    private static Dictionary<string, string> Read(string file) =>
        XDocument.Load(Path.Combine(Root(), "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    /// <summary>A text as the province's site shows it: its "__QC" text on the Québec site when there is one.</summary>
    private static string? Text(string language, string jurisdiction, string key) =>
        jurisdiction == "QC" && Texts[language].TryGetValue(key + "__QC", out var quebec) ? quebec
        : Texts[language].GetValueOrDefault(key);

    [GeneratedRegex(@"\[\[(?<key>[A-Za-z0-9_]+)(\|(?<arg>[^\]]*))?\]\]")]
    private static partial Regex Label();

    /// <summary>The text with each "[[Key]]" replaced by the app's label, as the page shows it.</summary>
    private static string Rendered(string language, string jurisdiction, string text) => Label().Replace(text, m =>
    {
        var label = Text(language, jurisdiction, m.Groups["key"].Value) ?? throw new Xunit.Sdk.XunitException($"no text {m.Groups["key"].Value}");
        return m.Groups["arg"].Success ? label.Replace("{0}", m.Groups["arg"].Value) : label;
    });

    /// <summary>Every text of a guide page on a province's site: title, description, purpose, steps, notes, next, captions.</summary>
    private static List<(string Key, string Text)> PageTexts(UserGuidePage page, string language, string jurisdiction)
    {
        var keys = new List<string> { "Title", "Description", "Purpose", "Next" };
        foreach (var part in new[] { "Step", "Note" })
            for (var i = 1; Texts[language].ContainsKey($"Ug{page.Key}{part}{i}"); i++) keys.Add($"{part}{i}");
        keys.AddRange(page.Screenshots.Select((_, i) => $"Shot{i + 1}"));
        return keys.Select(k => ($"Ug{page.Key}{k}", Rendered(language, jurisdiction, Text(language, jurisdiction, $"Ug{page.Key}{k}") ?? ""))).ToList();
    }

    private static readonly string[] Languages = ["en", "fr"];
    private static readonly string[] Provinces = ["ON", "QC"];

    [Fact]
    public void Every_guide_page_exists_in_both_languages()
    {
        Assert.True(UserGuide.Pages.Count >= 12, $"only {UserGuide.Pages.Count} user guide pages");
        Assert.Equal(UserGuide.Pages.Count, UserGuide.Pages.Select(p => p.Key).Distinct().Count());
        var slugs = UserGuide.Pages.SelectMany(p => new[] { p.SlugEn, p.SlugFr }).ToList();
        Assert.Equal(slugs.Count, slugs.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(slugs, s => Assert.Matches("^[a-z0-9]+(-[a-z0-9]+)*$", s));

        foreach (var page in UserGuide.Pages)
        {
            Assert.Same(page, UserGuide.Find(page.SlugEn));
            Assert.Same(page, UserGuide.Find(page.SlugFr.ToUpperInvariant()));
            foreach (var language in Languages)
            {
                foreach (var part in new[] { "Title", "Description", "Purpose", "Step1", "Step2", "Next" })
                    Assert.True(Texts[language].ContainsKey($"Ug{page.Key}{part}"), $"Ug{page.Key}{part} is missing in {language}");
                for (var i = 1; i <= page.Screenshots.Count; i++)
                    Assert.True(Texts[language].ContainsKey($"Ug{page.Key}Shot{i}"), $"Ug{page.Key}Shot{i} (a screenshot caption) is missing in {language}");
                Assert.False(Texts[language].ContainsKey($"Ug{page.Key}Shot{page.Screenshots.Count + 1}"), $"Ug{page.Key} has a caption without a screenshot");
            }
            Assert.InRange(page.Screenshots.Count, 1, 2);
        }

        // The two pages that serve the guide: /{culture}/user-guide and /{culture}/guide-utilisation, and a page under each.
        var index = File.ReadAllText(Path.Combine(Root(), "Pages", "Manual", "Index.cshtml"));
        var detail = File.ReadAllText(Path.Combine(Root(), "Pages", "Manual", "Detail.cshtml"));
        Assert.StartsWith($"@page \"/{{guide:regex(^({UserGuide.SegmentEn}|{UserGuide.SegmentFr})$)}}\"", index);
        Assert.StartsWith($"@page \"/{{guide:regex(^({UserGuide.SegmentEn}|{UserGuide.SegmentFr})$)}}/{{slug}}\"", detail);
        Assert.Equal("/user-guide/add-your-staff", UserGuide.PathFor(UserGuide.Find("add-your-staff")!, "en"));
        Assert.Equal("/guide-utilisation/ajouter-votre-personnel", UserGuide.PathFor(UserGuide.Find("add-your-staff")!, "fr"));
        Assert.Null(UserGuide.Next(UserGuide.Pages[^1]));
        Assert.Same(UserGuide.Pages[1], UserGuide.Next(UserGuide.Pages[0]));
    }

    [Fact]
    public void Titles_and_descriptions_fit_in_search_results_and_are_unique()
    {
        foreach (var jurisdiction in Provinces)
            foreach (var language in Languages)
            {
                var pages = UserGuide.Pages.Select(p => (Title: Text(language, jurisdiction, $"Ug{p.Key}Title")!, Description: Text(language, jurisdiction, $"Ug{p.Key}Description")!))
                    .Append((Title: Text(language, jurisdiction, "UgTitle")!, Description: Text(language, jurisdiction, "UgDescription")!)).ToList();
                Assert.Equal(pages.Count, pages.Select(p => p.Title).Distinct().Count());
                Assert.Equal(pages.Count, pages.Select(p => p.Description).Distinct().Count());
                foreach (var (title, description) in pages)
                {
                    Assert.True(description.Length is >= 50 and <= 155, $"{jurisdiction} {language}: \"{description}\" is {description.Length} characters (50 to 155)");
                    Assert.True(title.Length <= 60, $"{jurisdiction} {language}: the title \"{title}\" is longer than 60 characters");
                }
            }
    }

    [Fact]
    public void Steps_name_the_app_s_real_labels()
    {
        var pages = Directory.GetFiles(Path.Combine(Root(), "Pages"), "*.cshtml", SearchOption.AllDirectories).Select(File.ReadAllText).ToList();
        // A key named on a page: T["Key"], or a quoted key chosen on the page, such as T[sent ? "KeyA" : "KeyB"].
        var used = pages.SelectMany(p => Regex.Matches(p, @"""([A-Za-z0-9_]+)""").Select(m => m.Groups[1].Value)).ToHashSet();
        // Keys built from a prefix on the page, such as T["SignInContinueWith" + provider] or T["Status_" + status].
        // Also interpolated, such as T[$"KeyPersonRole_{role}"].
        var prefixes = pages.SelectMany(p => Regex.Matches(p, @"T\[""([A-Za-z0-9_]+)""\s*\+|T\[\$""([A-Za-z0-9_]+)\{")
            .Select(m => m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value)).ToHashSet();

        var problems = new List<string>();
        foreach (var language in Languages)
            foreach (var (key, text) in Texts[language].Where(kv => kv.Key.StartsWith("Ug")))
                foreach (Match label in Label().Matches(text))
                {
                    var name = label.Groups["key"].Value;
                    if (!Texts["en"].ContainsKey(name) || !Texts["fr"].ContainsKey(name)) problems.Add($"{key} ({language}): no text {name} in both languages");
                    else if (!used.Contains(name) && !prefixes.Any(name.StartsWith)) problems.Add($"{key} ({language}): {name} is not shown on any page");
                    if (label.Groups["arg"].Success != Texts["en"].GetValueOrDefault(name, "").Contains("{0}"))
                        problems.Add($"{key} ({language}): {name} takes {(label.Groups["arg"].Success ? "no" : "one")} value");
                }
        // The same labels in both languages, step by step.
        foreach (var (key, english) in Texts["en"].Where(kv => kv.Key.StartsWith("Ug")))
        {
            var en = Label().Matches(english).Select(m => m.Groups["key"].Value).Order().ToList();
            var fr = Label().Matches(Texts["fr"][key]).Select(m => m.Groups["key"].Value).Order().ToList();
            if (!en.SequenceEqual(fr)) problems.Add($"{key}: English names {string.Join(", ", en)}, French names {string.Join(", ", fr)}");
        }
        Assert.True(problems.Count == 0, "User guide labels:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void No_ontario_wording_on_quebec_pages_and_no_quebec_wording_on_ontario_pages()
    {
        string[] ontario = ["Ontario", "WSIB", "CSPAAT", "Employment Standards Act", "normes d'emploi", "normes d’emploi", "employment standards poster", "ministère du Travail de l'Ontario"];
        string[] quebec = ["Québec", "CNESST", "Loi 25", "Law 25", "confidentiality incident", "incidents de confidentialité"];
        var problems = new List<string>();
        foreach (var language in Languages)
        {
            var common = new[] { "UgTitle", "UgDescription", "UgIntro", "UgHelpPageHint" }.Select(k => (Key: k, Text: Text(language, "QC", k)!)).ToList();
            foreach (var page in UserGuide.Pages)
            {
                foreach (var (key, text) in PageTexts(page, language, "QC").Concat(common))
                    problems.AddRange(ontario.Where(w => text.Contains(w, StringComparison.OrdinalIgnoreCase)).Select(w => $"QC {language} {key}: \"{w}\""));
                foreach (var (key, text) in PageTexts(page, language, "ON"))
                    problems.AddRange(quebec.Where(w => text.Contains(w, StringComparison.OrdinalIgnoreCase)).Select(w => $"ON {language} {key}: \"{w}\""));
            }
        }
        Assert.True(problems.Count == 0, "Province wording:\n" + string.Join("\n", problems));

        // Each province's pages show the screenshots taken on its own site.
        Assert.Equal("/img/guide/qc/fr/signin.webp", UserGuide.ImagePath("QC", "fr", "signin"));
        Assert.Equal("/img/guide/on/en/signin.webp", UserGuide.ImagePath("ON", "en", "signin"));
        Assert.Contains("UserGuide.ImagePath(jurisdiction, culture, name)", File.ReadAllText(Path.Combine(Root(), "Pages", "Manual", "Detail.cshtml")));
    }

    [Fact]
    public void Every_screenshot_exists_for_each_province_and_language_and_stays_small()
    {
        var folder = Path.Combine(Root(), "wwwroot", "img", "guide");
        var expected = UserGuide.Pages.SelectMany(p => p.Screenshots)
            .SelectMany(name => Provinces.SelectMany(j => Languages.Select(l => UserGuide.ImagePath(j, l, name))))
            .Select(path => Path.GetFullPath(Path.Combine(Root(), "wwwroot", path.TrimStart('/'))))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Select(Path.GetFullPath).ToList();

        Assert.DoesNotContain(expected, f => !File.Exists(f));
        Assert.DoesNotContain(files, f => !expected.Contains(f));   // no picture left over
        Assert.All(files, f => Assert.True(new FileInfo(f).Length <= 120 * 1024, $"{f} is over 120 KB"));
        Assert.True(files.Sum(f => new FileInfo(f).Length) <= 4 * 1024 * 1024, "the guide's screenshots are over 4 MB in all");
        // WebP files: "RIFF....WEBP".
        Assert.All(files, f => Assert.Equal("WEBP", System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(f), 8, 4)));
    }

    /// <summary>Every signed-in page (Pages/App and Pages/Admin), by its Razor page name ("/App/Employees").</summary>
    private static List<string> AppPages() =>
        new[] { "App", "Admin" }.SelectMany(folder => Directory.GetFiles(Path.Combine(Root(), "Pages", folder), "*.cshtml"))
            .Where(f => !Path.GetFileName(f).StartsWith('_'))
            .Select(f => "/" + Path.GetFileName(Path.GetDirectoryName(f)) + "/" + Path.GetFileNameWithoutExtension(f))
            .ToList();

    [Fact]
    public void Every_app_page_has_a_help_link_that_resolves()
    {
        var appPages = AppPages();
        Assert.True(appPages.Count >= 20, $"only {appPages.Count} signed-in pages found");

        // The layout shows the link on every signed-in page, from the page being shown.
        var layout = File.ReadAllText(Path.Combine(Root(), "Pages", "Shared", "_Layout.cshtml"));
        Assert.Matches(@"@if \(signedIn\)\s*\{\s*@\*[^*]*\*@\s*<a [^>]*id=""page-help"" href=""@Complice\.Core\.Guides\.UserGuide\.HelpPath\(currentPage, language\)""", layout);
        Assert.DoesNotContain(Directory.GetFiles(Path.Combine(Root(), "Pages", "App"), "*.cshtml"), f => File.ReadAllText(f).Contains("Layout = null"));

        // Every page the guide names exists, and is named by one guide page only.
        var named = UserGuide.Pages.SelectMany(p => p.AppPages).ToList();
        Assert.DoesNotContain(named, p => !appPages.Contains(p));
        Assert.Equal(named.Count, named.Distinct().Count());

        var addresses = UserGuide.Pages.SelectMany(p => Languages.Select(l => $"/{l}{UserGuide.PathFor(p, l)}"))
            .Concat(Languages.Select(l => $"/{l}{UserGuide.ContentsPath(l)}")).ToHashSet();
        foreach (var page in appPages)
            foreach (var language in Languages)
            {
                var help = UserGuide.HelpPath(page, language);
                Assert.Contains(help, addresses);
                Assert.StartsWith($"/{language}/", help);
            }

        Assert.Equal("/en/user-guide/adopt-a-policy", UserGuide.HelpPath("/App/Policies", "en"));
        Assert.Equal("/fr/guide-utilisation/adopter-une-politique", UserGuide.HelpPath("/App/Policies", "fr"));
        Assert.Equal("/fr/guide-utilisation/personnel-sans-courriel", UserGuide.HelpPath("/App/SignOffSheet", "fr"));
        // Roadmap #87: key people, signatures by person and the sheet for one person have their guide pages.
        Assert.Equal("/en/user-guide/name-your-key-people", UserGuide.HelpPath("/App/KeyPeople", "en"));
        Assert.Equal("/fr/guide-utilisation/nommer-vos-personnes-cles", UserGuide.HelpPath("/App/KeyPeople", "fr"));
        Assert.Equal("/en/user-guide/signatures-by-email", UserGuide.HelpPath("/App/Signatures", "en"));
        Assert.Equal("/fr/guide-utilisation/personnel-sans-courriel", UserGuide.HelpPath("/App/SignOffSheetPerson", "fr"));
        // Round 6 (user guide): posters have their page; a page no guide page covers opens the contents.
        Assert.Equal("/en/user-guide/record-your-posters", UserGuide.HelpPath("/App/Posters", "en"));
        Assert.Equal("/fr/guide-utilisation/noter-vos-affiches", UserGuide.HelpPath("/App/PosterPack", "fr"));
        Assert.Equal("/en/user-guide", UserGuide.HelpPath("/App/Team", "en"));
        Assert.Equal("/fr/guide-utilisation", UserGuide.HelpPath(null, "fr"));
        // The main screens of the tasks each have their own page, not the contents.
        foreach (var page in new[] { "/App/Index", "/App/Business", "/App/Employees", "/App/EmployeeImport", "/App/Policies", "/App/Policy",
                     "/App/PolicyDocument", "/App/KeyPeople", "/App/Signatures", "/App/Training", "/App/Billing", "/App/Account" })
            Assert.NotNull(UserGuide.ForAppPage(page));
    }

    [Theory]
    [InlineData("ON")]
    [InlineData("QC")]
    public void The_guide_is_in_each_province_sitemap_in_both_languages(string jurisdiction)
    {
        var origin = jurisdiction == "QC" ? "https://complicequebec.ca" : "https://compliceontario.ca";
        var sitemap = Sitemap.Build(origin, jurisdiction, Sitemap.Pages(jurisdiction, [], new GuideLibrary(), new NewsLibrary()));
        var locs = sitemap.Descendants(Sitemap.Ns + "loc").Select(l => l.Value).ToList();
        Assert.Contains($"{origin}/en/user-guide", locs);
        Assert.Contains($"{origin}/fr/guide-utilisation", locs);
        foreach (var page in UserGuide.Pages)
        {
            var english = $"{origin}/en{UserGuide.PathFor(page, "en")}";
            var french = $"{origin}/fr{UserGuide.PathFor(page, "fr")}";
            Assert.Contains(english, locs);
            Assert.Contains(french, locs);
            Assert.False(SeoRules.IsPrivatePath(UserGuide.PathFor(page, "en")));
            // Each language names the other as its alternate.
            var entry = sitemap.Descendants(Sitemap.Ns + "url").Single(u => u.Element(Sitemap.Ns + "loc")!.Value == english);
            Assert.Contains(entry.Elements(Sitemap.Xhtml + "link"), l => (string)l.Attribute("hreflang")! == "fr-CA" && (string)l.Attribute("href")! == french);
        }

        // The page's own head tags name the other language's address (its slug differs).
        var links = PageLinks.For(origin, jurisdiction, "fr", "/fr/guide-utilisation/ajouter-votre-personnel", "/en/user-guide/add-your-staff");
        Assert.Contains(links.Alternates, a => a.HrefLang == "en-CA" && a.Href == $"{origin}/en/user-guide/add-your-staff");
        Assert.Contains("ViewData[\"AlternatePath\"]", File.ReadAllText(Path.Combine(Root(), "Pages", "Manual", "Detail.cshtml")));
        Assert.Contains("ViewData[\"AlternatePath\"]", File.ReadAllText(Path.Combine(Root(), "Pages", "Manual", "Index.cshtml")));
    }
}
