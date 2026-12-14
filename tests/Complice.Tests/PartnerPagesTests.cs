using System.Text.RegularExpressions;
using System.Xml.Linq;
using Complice.Core.Auth;

namespace Complice.Tests;

/// <summary>
/// The page for business support organizations (roadmap #59) and the partner page for accountants (#63): every text
/// exists in both languages, each province has its own wording (Québec content never on the Ontario site), and the
/// accountant plan says what the terms and the Clients page say.
/// </summary>
public partial class PartnerPagesTests
{
    private static readonly string[] Pages = ["SupportOrganizations.cshtml", "Accountants.cshtml"];

    private static string WebFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "Complice.Web");
    }

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(WebFolder(), "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    private static string Page(string name) => File.ReadAllText(Path.Combine(WebFolder(), "Pages", "Partners", name));

    private static IEnumerable<string> KeysUsed(string page) =>
        KeyPattern().Matches(Page(page)).Select(m => m.Groups[1].Value)
            .Concat(page == "SupportOrganizations.cshtml" ? ["SnBlurb", "SnInFrench", "SnInEnglish"] : []);

    [Theory]
    [InlineData("SharedResource.resx")]
    [InlineData("SharedResource.fr.resx")]
    public void Every_text_the_pages_use_exists(string file)
    {
        var texts = Texts(file);
        foreach (var page in Pages)
            Assert.All(KeysUsed(page), key => Assert.True(texts.ContainsKey(key), $"{page}: {key} missing in {file}"));
    }

    [Theory]
    [InlineData("SharedResource.resx")]
    [InlineData("SharedResource.fr.resx")]
    public void Each_province_has_its_own_wording(string file)
    {
        var texts = Texts(file);
        var keys = Pages.SelectMany(KeysUsed).Distinct().ToList();
        foreach (var key in keys)
        {
            // What a page shows on the Québec site: the Québec text when there is one, else the shared one.
            var quebec = texts.GetValueOrDefault(key + "__QC") ?? texts[key];
            Assert.DoesNotContain("Ontario", quebec);
            if (!texts.ContainsKey(key + "__QC")) Assert.DoesNotContain("Québec", texts[key]);
        }
        Assert.Contains("Québec", texts["SnBlurb__QC"]);
        Assert.Contains("Ontario", texts["SnBlurb"]);
    }

    [Fact]
    public void The_accountant_plan_matches_the_terms_and_the_clients_page()
    {
        Assert.Equal(25, Practices.MaxClients);
        var en = Texts("SharedResource.resx");
        var fr = Texts("SharedResource.fr.resx");
        Assert.Equal("$149/month", en["PriceAccountant"]);
        Assert.Equal("149\u00a0$/mois", fr["PriceAccountant"]);

        // The page takes the prices and the number of clients from the same texts and constant as the Clients page.
        var page = Page("Accountants.cshtml");
        Assert.Contains("T[\"PriceAccountant\"]", page);
        Assert.Contains("T[\"PriceAccountantYearly\"]", page);
        Assert.Contains("Practices.MaxClients", page);

        // The owner keeps control, as section 4 of the terms says.
        var terms = File.ReadAllText(Path.Combine(WebFolder(), "Pages", "Legal", "_TermsEn.cshtml"));
        Assert.Contains("its owner can remove the practice at any time from the Team page", terms);
        Assert.Contains("its owner can remove the practice at any time from the Team page", en["AccPlanOwner"]);
        Assert.Contains("goes back to its own trial or the free plan", en["AccPlanOwner"]);
    }

    [Fact]
    public void Both_pages_are_in_the_sitemap()
    {
        var seo = File.ReadAllText(Path.Combine(WebFolder(), "Seo", "SeoEndpoints.cs"));
        Assert.Contains("\"/for-business-support\"", seo);
        Assert.Contains("\"/for-accountants\"", seo);
        Assert.Contains("@page \"/for-business-support\"", Page("SupportOrganizations.cshtml"));
        Assert.Contains("@page \"/for-accountants\"", Page("Accountants.cshtml"));
    }

    [GeneratedRegex("T\\[\"([A-Za-z]+)\"")]
    private static partial Regex KeyPattern();
}
