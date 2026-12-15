using Complice.Core.Guides;
using Complice.Core.Jurisdictions;
using Complice.Core.News;
using Complice.Core.Seo;
using Microsoft.Extensions.Configuration;

namespace Complice.Tests;

/// <summary>
/// Director decision 2026-12-14: before the public launch, only the Québec site's public pages are opened to search
/// engines (Seo:IndexAllowList:QC), while Seo:NoIndex stays true. Everything else, and the whole Ontario site, stays
/// noindex and out of the sitemap (docs/seo/search-console-steps.md).
/// </summary>
public class SeoAllowListTests
{
    /// <summary>The value the Director sets on Azure (app setting Seo__IndexAllowList__QC).</summary>
    public const string QuebecValue = "home,pilot,guides,tools,pricing,accountants,user-guide";

    private static readonly JurisdictionOptions Production = new()
    {
        Hosts = new(StringComparer.OrdinalIgnoreCase)
        {
            ["compliceontario.ca"] = "ON", ["www.compliceontario.ca"] = "ON", ["complicequebec.ca"] = "QC", ["www.complicequebec.ca"] = "QC",
        },
        BaseUrls = new(StringComparer.OrdinalIgnoreCase) { ["ON"] = "https://compliceontario.ca", ["QC"] = "https://complicequebec.ca" },
    };

    private static SeoOptions PrivateWithQuebecOpen() => new()
    {
        NoIndex = true,
        IndexAllowList = new(StringComparer.OrdinalIgnoreCase) { ["QC"] = QuebecValue },
    };

    private static readonly GuideLibrary Guides = new();

    [Fact]
    public void The_setting_binds_from_configuration_per_province_and_is_empty_by_default()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Seo:NoIndex"] = "true",
            ["Seo:IndexAllowList:QC"] = " Home, guides ,TOOLS",
        }).Build();
        var seo = config.GetSection(SeoOptions.SectionName).Get<SeoOptions>()!;
        Assert.True(seo.NoIndex);
        Assert.Equal(["home", "guides", "tools"], seo.AllowedGroups("QC"));
        Assert.Equal(["home", "guides", "tools"], seo.AllowedGroups("qc"));
        Assert.Empty(seo.AllowedGroups("ON"));

        Assert.Empty(new SeoOptions().AllowedGroups("QC"));
        Assert.Empty(new SeoOptions { NoIndex = true }.AllowedGroups("QC"));
    }

    [Fact]
    public void Every_group_of_the_quebec_value_exists_and_a_typo_is_reported()
    {
        Assert.Empty(SeoRules.UnknownGroups(PrivateWithQuebecOpen()));
        var typo = new SeoOptions { IndexAllowList = new() { ["QC"] = "home,guide" } };
        Assert.Equal(["guide"], SeoRules.UnknownGroups(typo));
        Assert.False(SeoRules.IsIndexable(new SeoOptions { NoIndex = true, IndexAllowList = typo.IndexAllowList },
            Production, "complicequebec.ca", "/fr/guides"));
    }

    [Theory]
    [InlineData("/", true)]
    [InlineData("/fr", true)]
    [InlineData("/en/", true)]
    [InlineData("/fr/pilot", true)]
    [InlineData("/fr/guides", true)]
    [InlineData("/fr/guides/indemnite-de-vacances-quebec", true)]
    [InlineData("/en/guides/quebec-vacation-pay", true)]
    [InlineData("/fr/tools", true)]
    [InlineData("/fr/tools/which-rules-apply", true)]
    [InlineData("/en/tools/quebec-vacation-pay-calculator", true)]
    [InlineData("/fr/pricing", true)]
    [InlineData("/fr/for-accountants", true)]
    [InlineData("/fr/guide-utilisation", true)]
    [InlineData("/fr/guide-utilisation/ajouter-votre-personnel", true)]
    [InlineData("/en/user-guide", true)]
    [InlineData("/FR/Guides/", true)]
    // Not in the list: stays noindex.
    [InlineData("/fr/obligations", false)]
    [InlineData("/fr/obligations/harassment-policy", false)]
    [InlineData("/fr/help", false)]
    [InlineData("/fr/help/where-to-get-a-person", false)]
    [InlineData("/fr/for-business-support", false)]
    [InlineData("/fr/news", false)]
    [InlineData("/fr/terms", false)]
    [InlineData("/fr/privacy", false)]
    [InlineData("/fr/disclaimer", false)]
    [InlineData("/fr/pricingx", false)]
    [InlineData("/fr/toolsx", false)]
    [InlineData("/css/site.css", false)]
    [InlineData("/sitemap.xml", false)]
    // Private, whatever the list says.
    [InlineData("/fr/app", false)]
    [InlineData("/fr/app/employees", false)]
    [InlineData("/fr/admin", false)]
    [InlineData("/fr/account/signin", false)]
    [InlineData("/fr/sign/abc123", false)]
    [InlineData("/fr/email-preferences/abc", false)]
    [InlineData("/fr/news/subscribe", false)]
    [InlineData("/fr/error", false)]
    [InlineData("/calendar/abc.ics", false)]
    public void On_the_quebec_domain_only_the_allowed_groups_may_be_listed(string path, bool indexable)
    {
        var seo = PrivateWithQuebecOpen();
        Assert.Equal(indexable, SeoRules.IsIndexable(seo, Production, "complicequebec.ca", path));
        Assert.Equal(indexable, SeoRules.IsIndexable(seo, Production, "www.complicequebec.ca", path));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/en")]
    [InlineData("/en/guides")]
    [InlineData("/en/guides/vacation-pay")]
    [InlineData("/en/tools/which-rules-apply")]
    [InlineData("/en/pricing")]
    [InlineData("/en/pilot")]
    [InlineData("/en/for-accountants")]
    [InlineData("/en/user-guide")]
    public void The_ontario_domain_and_other_addresses_stay_private(string path)
    {
        var seo = PrivateWithQuebecOpen();
        Assert.False(SeoRules.IsIndexable(seo, Production, "compliceontario.ca", path));
        Assert.False(SeoRules.IsIndexable(seo, Production, "www.compliceontario.ca", path));
        Assert.False(SeoRules.IsIndexable(seo, Production, "complice-on-1a2b3c.azurewebsites.net", path));
        Assert.False(SeoRules.IsIndexable(seo, Production, "20.1.2.3", path));
    }

    [Fact]
    public void Which_hosts_are_open_in_part()
    {
        var seo = PrivateWithQuebecOpen();
        Assert.True(SeoRules.IsPartlyOpenHost(seo, Production, "complicequebec.ca"));
        Assert.False(SeoRules.IsPartlyOpenHost(seo, Production, "compliceontario.ca"));
        Assert.False(SeoRules.IsPartlyOpenHost(seo, Production, "complice-on-1a2b3c.azurewebsites.net"));
        Assert.False(SeoRules.IsPublicHost(seo, Production, "complicequebec.ca"));

        // Empty by default: a private site stays wholly private.
        Assert.False(SeoRules.IsPartlyOpenHost(new SeoOptions { NoIndex = true }, Production, "complicequebec.ca"));
        Assert.False(SeoRules.IsIndexable(new SeoOptions { NoIndex = true }, Production, "complicequebec.ca", "/fr"));

        // Once public (Seo:NoIndex false), the list is ignored: every public page on both domains, as before.
        var launched = new SeoOptions { NoIndex = false, IndexAllowList = seo.IndexAllowList };
        Assert.False(SeoRules.IsPartlyOpenHost(launched, Production, "complicequebec.ca"));
        Assert.True(SeoRules.IsIndexable(launched, Production, "complicequebec.ca", "/fr/obligations"));
        Assert.True(SeoRules.IsIndexable(launched, Production, "compliceontario.ca", "/en/guides"));
        Assert.False(SeoRules.IsIndexable(launched, Production, "compliceontario.ca", "/en/app"));
        Assert.False(SeoRules.IsIndexable(launched, Production, "complice-on-1a2b3c.azurewebsites.net", "/en"));
    }

    [Fact]
    public void Local_development_is_unchanged()
    {
        var development = new JurisdictionOptions
        {
            Hosts = new(StringComparer.OrdinalIgnoreCase) { ["localhost"] = "ON", ["quebec.dev.localhost"] = "QC" },
        };
        var seo = new SeoOptions();   // appsettings.Development.json sets no Seo section
        Assert.True(SeoRules.IsPublicHost(seo, development, "localhost"));
        Assert.True(SeoRules.IsIndexable(seo, development, "quebec.dev.localhost", "/fr/obligations"));
        Assert.False(SeoRules.IsPartlyOpenHost(seo, development, "quebec.dev.localhost"));
    }

    [Fact]
    public void The_quebec_sitemap_lists_only_the_allowed_pages_and_their_alternates_are_allowed_too()
    {
        var seo = PrivateWithQuebecOpen();
        var groups = seo.AllowedGroups("QC");
        var rules = new[] { new SitemapRule("harassment-policy") };
        var pages = Sitemap.OnlyGroups(Sitemap.Pages("QC", rules, Guides, new NewsLibrary()), groups);
        var origin = "https://complicequebec.ca";
        var sitemap = Sitemap.Build(origin, "QC", pages);
        var locs = sitemap.Descendants(Sitemap.Ns + "loc").Select(l => l.Value).ToList();
        var hrefs = sitemap.Descendants(Sitemap.Xhtml + "link").Select(l => (string)l.Attribute("href")!).ToList();

        // Every address, and every hreflang alternate, is an allowed page on the Québec domain.
        Assert.All(locs.Concat(hrefs), url =>
        {
            Assert.StartsWith(origin + "/", url);
            Assert.True(SeoRules.IsIndexable(seo, Production, "complicequebec.ca", url[origin.Length..]), $"{url} says noindex");
        });

        foreach (var language in SeoRules.Languages)
        {
            foreach (var path in new[] { "", "/pilot", "/guides", "/tools", "/tools/which-rules-apply", "/pricing", "/for-accountants",
                         "/tools/quebec-vacation-pay-calculator", UserGuide.ContentsPath(language) })
                Assert.Contains($"{origin}/{language}{path}", locs);
            foreach (var path in new[] { "/obligations", "/obligations/harassment-policy", "/help", "/terms", "/privacy", "/disclaimer", "/for-business-support" })
                Assert.DoesNotContain($"{origin}/{language}{path}", locs);
        }
        foreach (var guide in Guides.For("QC"))
        {
            Assert.Contains($"{origin}/en/guides/{guide.Slug}", locs);
            Assert.Contains($"{origin}/fr/guides/{guide.SlugFr}", locs);
        }
        foreach (var page in UserGuide.Pages)
            Assert.Contains($"{origin}/fr{UserGuide.PathFor(page, "fr")}", locs);
        // Ontario guides and tools never appear on the Québec site.
        foreach (var guide in Guides.All.Where(g => g.Jurisdiction != "QC"))
            Assert.DoesNotContain($"{origin}/en/guides/{guide.Slug}", locs);
        Assert.DoesNotContain($"{origin}/en/tools/vacation-pay-calculator", locs);
        Assert.Equal(locs.Count, locs.Distinct().Count());
    }

    [Fact]
    public void The_pilot_page_is_listed_only_when_its_group_is_allowed()
    {
        var all = Sitemap.Pages("QC", [], Guides, new NewsLibrary());
        Assert.DoesNotContain(all, p => p.PathEn == Sitemap.PilotPath);
        Assert.Contains(Sitemap.OnlyGroups(all, ["pilot"]), p => p.PathEn == Sitemap.PilotPath);
        Assert.DoesNotContain(Sitemap.OnlyGroups(all, ["guides"]), p => p.PathEn == Sitemap.PilotPath);
    }

    [Theory]
    [InlineData("/fr/guides/indemnite-de-vacances-quebec", "fr")]
    [InlineData("/en/guides/quebec-vacation-pay", "en")]
    [InlineData("/fr/tools/which-rules-apply", "fr")]
    [InlineData("/fr", "fr")]
    [InlineData("/en/pricing", "en")]
    public void Canonical_and_alternates_of_an_open_quebec_page_are_open_quebec_pages(string path, string language)
    {
        var seo = PrivateWithQuebecOpen();
        var guide = Guides.For("QC").FirstOrDefault(g => path.EndsWith("/" + g.Slug) || path.EndsWith("/" + g.SlugFr));
        var alternate = guide is null ? null : "/" + (language == "fr" ? "en" : "fr") + "/guides/" + (language == "fr" ? guide.Slug : guide.SlugFr);
        var links = PageLinks.For("https://complicequebec.ca", "QC", language, path, alternate);
        foreach (var url in links.Alternates.Select(a => a.Href).Append(links.Canonical))
        {
            Assert.StartsWith("https://complicequebec.ca/", url);
            Assert.True(SeoRules.IsIndexable(seo, Production, "complicequebec.ca", url["https://complicequebec.ca".Length..]), url);
        }
    }

    [Fact]
    public void Robots_on_the_quebec_domain_opens_the_public_pages_and_on_ontario_closes_everything()
    {
        // SeoEndpoints: a partly open host gets the public robots.txt (private areas closed, sitemap named), so
        // crawlers can read the noindex of the pages left out; Ontario still gets "Disallow: /".
        var seo = PrivateWithQuebecOpen();
        var quebec = SeoRules.RobotsTxt(SeoRules.IsPublicHost(seo, Production, "complicequebec.ca")
            || SeoRules.IsPartlyOpenHost(seo, Production, "complicequebec.ca"), "https://complicequebec.ca");
        Assert.DoesNotContain("Disallow: /\n", quebec);
        Assert.Contains("Sitemap: https://complicequebec.ca/sitemap.xml", quebec);
        Assert.Contains("Disallow: /fr/app\n", quebec);

        var ontario = SeoRules.RobotsTxt(SeoRules.IsPublicHost(seo, Production, "compliceontario.ca")
            || SeoRules.IsPartlyOpenHost(seo, Production, "compliceontario.ca"), "https://compliceontario.ca");
        Assert.Equal("User-agent: *\nDisallow: /\n", ontario);
    }

    [Theory]
    [InlineData("/robots.txt")]
    [InlineData("/sitemap.xml")]
    [InlineData("/Sitemap.XML")]
    public void Robots_and_sitemap_never_carry_a_noindex_header_and_answer_head(string path)
    {
        // Search Console showed "couldn't fetch" for a sitemap sent with X-Robots-Tag, and HEAD answered 405.
        var seo = PrivateWithQuebecOpen();
        Assert.Null(SeoRules.RobotsHeader(seo, Production, "complicequebec.ca", path));
        Assert.Null(SeoRules.RobotsHeader(seo, Production, "www.complicequebec.ca", path));
        Assert.Null(SeoRules.RobotsHeader(seo, Production, "compliceontario.ca", path));
        Assert.Contains("HEAD", SeoRules.CrawlerFileMethods);
        Assert.Contains("GET", SeoRules.CrawlerFileMethods);
    }

    [Theory]
    [InlineData("complicequebec.ca", "/fr/obligations")]
    [InlineData("complicequebec.ca", "/fr/help")]
    [InlineData("complicequebec.ca", "/fr/account/signin")]
    [InlineData("complicequebec.ca", "/fr/app")]
    [InlineData("complicequebec.ca", "/error")]
    [InlineData("compliceontario.ca", "/en")]
    [InlineData("compliceontario.ca", "/en/guides")]
    [InlineData("complice-on-1a2b3c.azurewebsites.net", "/en")]
    public void Pages_that_may_not_be_listed_still_get_the_noindex_header(string host, string path) =>
        Assert.Equal("noindex, nofollow", SeoRules.RobotsHeader(PrivateWithQuebecOpen(), Production, host, path));

    [Theory]
    [InlineData("/fr")]
    [InlineData("/fr/guides/indemnite-de-vacances-quebec")]
    [InlineData("/en/pricing")]
    public void Allowed_quebec_pages_get_no_noindex_header(string path) =>
        Assert.Null(SeoRules.RobotsHeader(PrivateWithQuebecOpen(), Production, "complicequebec.ca", path));
}
