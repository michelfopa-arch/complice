using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Complice.Core.Data;
using Complice.Core.Guides;
using Complice.Core.Jurisdictions;
using Complice.Core.News;
using Complice.Core.Rules;
using Complice.Core.Seo;

namespace Complice.Tests;

/// <summary>
/// What search engines see (docs/seo/technical-audit-2026-12.md): one sitemap per province domain with only its public
/// pages, canonical and hreflang on the page's own domain, noindex on everything private, and well-formed JSON-LD.
/// </summary>
public partial class SeoTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly GuideLibrary Guides = new();
    private static readonly NewsLibrary News = new();

    private static readonly Dictionary<string, string> Origins = new()
    {
        ["ON"] = "https://compliceontario.ca",
        ["QC"] = "https://complicequebec.ca",
    };

    private static readonly JurisdictionOptions Production = new()
    {
        Hosts = new(StringComparer.OrdinalIgnoreCase)
        {
            ["compliceontario.ca"] = "ON", ["www.compliceontario.ca"] = "ON", ["complicequebec.ca"] = "QC", ["www.complicequebec.ca"] = "QC",
        },
        BaseUrls = new(StringComparer.OrdinalIgnoreCase) { ["ON"] = Origins["ON"], ["QC"] = Origins["QC"] },
    };

    private static string WebRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "Complice.Web");
    }

    /// <summary>Every Razor page and its address in English ("/en/guides/{slug}"), from its @page directive.</summary>
    private static Dictionary<string, string> Routes()
    {
        var pages = Path.Combine(WebRoot(), "Pages");
        var routes = new Dictionary<string, string>();
        foreach (var file in Directory.EnumerateFiles(pages, "*.cshtml", SearchOption.AllDirectories))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            if (name.StartsWith('_')) continue;
            var directive = PageDirective().Match(File.ReadAllText(file));
            if (!directive.Success) continue;
            var template = directive.Groups["t"].Value;
            var relative = Path.GetRelativePath(pages, file).Replace('\\', '/')[..^".cshtml".Length];
            string route;
            if (template.StartsWith('/')) route = template;
            else
            {
                var folder = relative.EndsWith("/Index") ? relative[..^"/Index".Length] : relative == "Index" ? "" : relative;
                route = "/" + folder + (template.Length > 0 ? "/" + template : "");
            }
            routes[relative] = ("/en" + route.TrimEnd('/')).ToLowerInvariant();
        }
        return routes;
    }

    [GeneratedRegex(@"^﻿?@page(?:\s+""(?<t>[^""]*)"")?", RegexOptions.Multiline)]
    private static partial Regex PageDirective();

    private static async Task<XDocument> SitemapAsync(string jurisdiction)
    {
        var rules = (await new ObligationData(Connections).PublicListAsync(jurisdiction))
            .Select(o => new SitemapRule(o.Slug, DateOnly.FromDateTime(o.EffectiveFrom)));
        return Sitemap.Build(Origins[jurisdiction], jurisdiction, Sitemap.Pages(jurisdiction, rules, Guides, News, new DateOnly(2026, 12, 14)));
    }

    private static List<string> Locs(XDocument sitemap) => sitemap.Descendants(Sitemap.Ns + "loc").Select(l => l.Value).ToList();

    [Theory]
    [InlineData("ON")]
    [InlineData("QC")]
    public async Task Each_province_sitemap_lists_only_its_own_public_pages_on_its_own_domain(string jurisdiction)
    {
        var sitemap = await SitemapAsync(jurisdiction);
        var origin = Origins[jurisdiction];
        var other = Origins.Single(o => o.Key != jurisdiction).Value;
        var locs = Locs(sitemap);
        var hrefs = sitemap.Descendants(Sitemap.Xhtml + "link").Select(l => (string)l.Attribute("href")!).ToList();

        Assert.NotEmpty(locs);
        Assert.Equal(locs.Count, locs.Distinct().Count());
        Assert.All(locs.Concat(hrefs), url => Assert.StartsWith(origin + "/", url));
        Assert.DoesNotContain(other, sitemap.ToString());

        // Never a private page, and every address is a page that exists.
        var routes = Routes().Values.Select(r => new Regex("^" + Regex.Replace(Regex.Escape(r), @"\\\{[^}]*}|\{[^}]*}", "[^/]+") + "$")).ToList();
        foreach (var loc in locs)
        {
            var path = loc[origin.Length..];
            Assert.False(SeoRules.IsPrivatePath(path), $"{loc} is private");
            Assert.Matches("^/(en|fr)(/|$)", path);
            var english = "/en" + path[3..];
            Assert.True(routes.Any(r => r.IsMatch(english)), $"{loc}: no page has this address");
        }

        // Guides, news and tools of the other province never appear.
        foreach (var guide in Guides.All.Where(g => g.Jurisdiction != jurisdiction))
        {
            Assert.DoesNotContain($"{origin}/en/guides/{guide.Slug}", locs);
            Assert.DoesNotContain($"{origin}/fr/guides/{guide.SlugFr}", locs);
        }
        foreach (var guide in Guides.For(jurisdiction))
        {
            Assert.Contains($"{origin}/en/guides/{guide.Slug}", locs);
            Assert.Contains($"{origin}/fr/guides/{guide.SlugFr}", locs);
        }
        foreach (var item in News.All.Where(i => !string.Equals(i.Jurisdiction, jurisdiction, StringComparison.OrdinalIgnoreCase)))
            Assert.DoesNotContain($"{origin}/en/news/{item.Slug}", locs);
        foreach (var tool in PublicTools.All)
            Assert.Equal(tool.IsOn(jurisdiction), locs.Contains($"{origin}/en{Sitemap.ToolPaths[tool.Page]}"));

        // The pages a visitor of this province's site looks for are there, in both languages.
        foreach (var path in new[] { "", "/obligations", "/tools", "/tools/which-rules-apply", "/guides", "/pricing", "/terms", "/privacy", "/disclaimer", "/for-accountants" })
            foreach (var language in SeoRules.Languages)
                Assert.Contains($"{origin}/{language}{path}", locs);
    }

    [Theory]
    [InlineData("ON", "en")]
    [InlineData("QC", "fr")]
    public async Task Each_sitemap_address_names_its_two_languages_and_the_default(string jurisdiction, string xDefault)
    {
        var sitemap = await SitemapAsync(jurisdiction);
        foreach (var url in sitemap.Descendants(Sitemap.Ns + "url"))
        {
            var links = url.Elements(Sitemap.Xhtml + "link").ToDictionary(l => (string)l.Attribute("hreflang")!, l => (string)l.Attribute("href")!);
            Assert.Equal(["en-CA", "fr-CA", "x-default"], links.Keys.Order().ToArray());
            Assert.Contains(url.Element(Sitemap.Ns + "loc")!.Value, links.Values);
            Assert.Equal(links[$"{xDefault}-CA"], links["x-default"]);
            Assert.StartsWith(Origins[jurisdiction] + "/en", links["en-CA"]);
            Assert.StartsWith(Origins[jurisdiction] + "/fr", links["fr-CA"]);
        }

        // A guide carries the date it was last checked.
        var guide = Guides.For(jurisdiction)[0];
        var entry = sitemap.Descendants(Sitemap.Ns + "url").Single(u => u.Element(Sitemap.Ns + "loc")!.Value == $"{Origins[jurisdiction]}/fr/guides/{guide.SlugFr}");
        Assert.Equal(guide.Updated.ToString("yyyy-MM-dd"), entry.Element(Sitemap.Ns + "lastmod")!.Value);
    }

    [Fact]
    public void Robots_closes_everything_while_private_and_names_the_sitemap_once_public()
    {
        var closed = SeoRules.RobotsTxt(isPublic: false, "https://complicequebec.ca");
        Assert.Contains("Disallow: /\n", closed);
        Assert.DoesNotContain("Sitemap", closed);

        var open = SeoRules.RobotsTxt(isPublic: true, "https://complicequebec.ca");
        Assert.DoesNotContain("Disallow: /\n", open);
        Assert.Contains("Sitemap: https://complicequebec.ca/sitemap.xml", open);
        Assert.Contains("Disallow: /fr/app\n", open);
        Assert.Contains("Disallow: /en/sign\n", open);
        Assert.Contains("Disallow: /fr/news/confirm\n", open);
        Assert.DoesNotContain("guides", open);
        Assert.DoesNotContain("compliceontario", open);
    }

    [Fact]
    public void Only_a_province_domain_of_a_public_site_may_be_listed()
    {
        Assert.False(SeoRules.IsPublicHost(new SeoOptions { NoIndex = true }, Production, "complicequebec.ca"));
        Assert.True(SeoRules.IsPublicHost(new SeoOptions(), Production, "complicequebec.ca"));
        Assert.True(SeoRules.IsPublicHost(new SeoOptions(), Production, "WWW.compliceontario.ca"));
        Assert.False(SeoRules.IsPublicHost(new SeoOptions(), Production, "complice-on-web.azurewebsites.net"));
        Assert.False(SeoRules.IsPublicHost(new SeoOptions(), Production, "20.1.2.3"));
    }

    [Theory]
    [InlineData("/en/app", true)]
    [InlineData("/fr/app/employees", true)]
    [InlineData("/en/admin", true)]
    [InlineData("/en/account/signin", true)]
    [InlineData("/FR/Account/Verify", true)]
    [InlineData("/en/sign/abc123", true)]
    [InlineData("/fr/email-preferences/abc", true)]
    [InlineData("/en/news/subscribe", true)]
    [InlineData("/en/news/confirm/abc", true)]
    [InlineData("/fr/news/unsubscribe/abc", true)]
    [InlineData("/en/suggest-a-question", true)]
    [InlineData("/fr/error", true)]
    [InlineData("/calendar/abc.ics", true)]
    [InlineData("/fr/closed-download/abc", true)]
    [InlineData("/en", false)]
    [InlineData("/fr/guides/paie-de-vacances", false)]
    [InlineData("/en/news", false)]
    [InlineData("/en/news/2026-12-ontario", false)]
    [InlineData("/en/tools/vacation-pay-calculator", false)]
    [InlineData("/en/apply", false)]
    [InlineData("/en/pricing", false)]
    public void Private_addresses_are_never_listed(string path, bool isPrivate) =>
        Assert.Equal(isPrivate, SeoRules.IsPrivatePath(path));

    [Fact]
    public void Every_app_account_and_link_page_is_private()
    {
        var routes = Routes();
        var mustBePrivate = routes.Where(r => r.Key.StartsWith("App/") || r.Key.StartsWith("Account/") || r.Key.StartsWith("Admin/")
            || r.Key is "Sign" or "EmailPreferences" or "News/Confirm" or "News/Unsubscribe" or "News/Subscribe" or "SuggestQuestion" or "Error").ToList();
        Assert.True(mustBePrivate.Count > 30, $"only {mustBePrivate.Count} private pages found");
        foreach (var (page, route) in mustBePrivate)
        {
            var sample = Regex.Replace(route, @"\{[^}]*\}", "x");
            Assert.True(SeoRules.IsPrivatePath(sample), $"{page} ({sample}) could be listed by search engines");
            Assert.True(SeoRules.IsPrivatePath("/fr" + sample[3..]), $"{page} in French could be listed");
        }
    }

    [Theory]
    [InlineData("QC", "fr", "/fr/guides/paie-de-vacances?x=1", "/en/guides/vacation-pay", "https://complicequebec.ca", "/fr/guides/paie-de-vacances")]
    [InlineData("ON", "en", "/en/guides/vacation-pay", "/fr/guides/paie-de-vacances", "https://compliceontario.ca", "/en/guides/vacation-pay")]
    [InlineData("ON", "fr", "/fr/obligations/job-postings", null, "https://compliceontario.ca", "/en/obligations/job-postings")]
    [InlineData("QC", "en", "/en", null, "https://complicequebec.ca", "/fr")]
    public void Canonical_and_alternates_stay_on_the_page_s_own_domain(
        string jurisdiction, string language, string path, string? alternatePath, string origin, string xDefaultPath)
    {
        var links = PageLinks.For(SeoRules.Origin(Production, jurisdiction, "https://complice-on-web.azurewebsites.net"), jurisdiction, language, path, alternatePath);
        Assert.Equal(origin + path.Split('?')[0], links.Canonical);
        Assert.Equal(["en-CA", "fr-CA", "x-default"], links.Alternates.Select(a => a.HrefLang).ToArray());
        Assert.All(links.Alternates, a => Assert.StartsWith(origin + "/", a.Href + "/"));
        Assert.Equal(origin + xDefaultPath, links.Alternates.Single(a => a.HrefLang == "x-default").Href);
        Assert.Contains(links.Alternates, a => a.HrefLang == $"{language}-CA" && a.Href == links.Canonical);
        var otherOrigin = Origins.Values.Single(o => o != origin);
        Assert.DoesNotContain(links.Alternates, a => a.Href.StartsWith(otherOrigin));
    }

    [Fact]
    public void The_layout_takes_its_head_tags_from_the_seo_partial()
    {
        var layout = File.ReadAllText(Path.Combine(WebRoot(), "Pages", "Shared", "_Layout.cshtml"));
        Assert.Contains("<partial name=\"_SeoHead\" />", layout);
        Assert.DoesNotContain("hreflang", layout);
        Assert.DoesNotContain("<title>", layout);
    }

    [Fact]
    public void Guide_titles_and_descriptions_are_unique_on_each_site_and_fit_in_results()
    {
        foreach (var jurisdiction in new[] { "ON", "QC" })
            foreach (var language in SeoRules.Languages)
            {
                var texts = Guides.For(jurisdiction).Select(g => g.Text(language)).ToList();
                Assert.Equal(texts.Count, texts.Select(t => t.Title).Distinct().Count());
                Assert.Equal(texts.Count, texts.Select(t => t.Description).Distinct().Count());
                Assert.All(texts, t => Assert.InRange(SeoRules.MetaDescription(t.Description)!.Length, 50, SeoRules.MaxDescription));
            }
    }

    [Fact]
    public void Descriptions_are_cut_at_a_word_and_titles_keep_their_words()
    {
        var text = string.Join(' ', Enumerable.Repeat("employeur", 30));
        var cut = SeoRules.MetaDescription(text)!;
        Assert.True(cut.Length <= SeoRules.MaxDescription);
        Assert.EndsWith("employeur…", cut);
        Assert.Equal("Short text.", SeoRules.MetaDescription("  Short \n text. "));
        Assert.Null(SeoRules.MetaDescription(" "));

        Assert.Equal("Help · Complice", SeoRules.PageTitle("Help"));
        Assert.Equal("Complice Québec : règles du travail", SeoRules.PageTitle("Complice Québec : règles du travail"));
        var longTitle = "Certificat de décharge de la CSPAAT : quoi vérifier quand vous faites appel à une entreprise sous-traitante";
        Assert.Equal(longTitle, SeoRules.PageTitle(longTitle));
    }

    [Fact]
    public void Structured_data_is_well_formed_json_ld()
    {
        var guide = Guides.For("QC")[0];
        var origin = Origins["QC"];
        var items = new[]
        {
            JsonLd.Organization("QC", origin, "fr"),
            JsonLd.WebSite("QC", origin, "fr"),
            JsonLd.BreadcrumbList([("Complice Québec", origin + "/fr"), ("Guides", origin + "/fr/guides"), (guide.Fr.Title, origin + "/fr/guides/" + guide.SlugFr)]),
            JsonLd.Article("Article", "QC", origin, origin + "/fr/guides/" + guide.SlugFr, "fr", guide.Fr.Title, guide.Fr.Description, guide.Updated),
            JsonLd.FaqPage([("Pourquoi?", "Parce que.")], "fr"),
        };
        foreach (var item in items)
        {
            var json = JsonLd.Serialize(item);
            using var document = JsonDocument.Parse(json);
            Assert.Equal("https://schema.org", document.RootElement.GetProperty("@context").GetString());
            Assert.False(string.IsNullOrEmpty(document.RootElement.GetProperty("@type").GetString()));
            Assert.DoesNotContain("compliceontario", json);
        }

        var article = JsonDocument.Parse(JsonLd.Serialize(items[3])).RootElement;
        Assert.Equal(guide.Updated.ToString("yyyy-MM-dd"), article.GetProperty("dateModified").GetString());
        Assert.Equal("fr-CA", article.GetProperty("inLanguage").GetString());
        Assert.Equal(guide.Fr.Title, article.GetProperty("headline").GetString());
        var crumbs = JsonDocument.Parse(JsonLd.Serialize(items[2])).RootElement.GetProperty("itemListElement");
        Assert.Equal(3, crumbs.GetArrayLength());
        Assert.Equal(3, crumbs[2].GetProperty("position").GetInt32());

        // A title can never close the script block it sits in.
        var hostile = JsonLd.Serialize(JsonLd.FaqPage([("</script><script>alert(1)</script>", "a & b")], "en"));
        Assert.DoesNotContain("</", hostile);
        Assert.DoesNotContain("<script", hostile);
        Assert.Equal("</script><script>alert(1)</script>", JsonNode.Parse(hostile)!["mainEntity"]![0]!["name"]!.GetValue<string>());
    }

    [Fact]
    public void The_help_page_questions_become_faq_structured_data()
    {
        const string html = """
            <h2>Signing in</h2>
            <details><summary>Why is there no password?</summary>
            <p>You type your email and we get a <a href="/en/terms">code</a>. It works for 10&nbsp;minutes &amp; once.</p></details>
            <details><summary>Empty</summary></details>
            """;
        var questions = JsonLd.QuestionsFromDetails(html);
        var (question, answer) = Assert.Single(questions);
        Assert.Equal("Why is there no password?", question);
        Assert.Equal("You type your email and we get a code. It works for 10 minutes & once.", answer);

        foreach (var file in new[] { "_HelpEn.cshtml", "_HelpFr.cshtml" })
        {
            var source = File.ReadAllText(Path.Combine(WebRoot(), "Pages", file));
            Assert.True(JsonLd.QuestionsFromDetails(source).Count >= 10, $"{file}: the help page is no longer written as questions");
        }
    }
}
