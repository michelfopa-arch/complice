using System.Text.RegularExpressions;
using System.Xml.Linq;
using Complice.Core.Billing;
using Complice.Core.Pricing;

namespace Complice.Tests;

/// <summary>
/// The pricing page (roadmap #71): "no contract" says what the terms and the Stripe portal settings do, the comparison
/// is by kind of tool and names no product, each province sees only its own wording and official sources, and no text
/// promises compliance.
/// </summary>
public partial class PricingPageTests
{
    // Products from docs/research/competitors-2026-12.md: the page compares kinds of tools, never these.
    private static readonly string[] Products =
    [
        "Peninsula", "BrightHR", "Citation", "HRdownloads", "PolicyPro", "First Reference", "Employment Hero", "Humi",
        "Folks", "Nethris", "Employeur D", "Knit", "Wonder.legal", "DocuSign", "CFIB", "FCEI", "Desjardins",
    ];

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static string WebFile(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    private static readonly string Page = WebFile("Pages", "Pricing.cshtml");

    /// <summary>Every text key the page shows: those written in the page and every cell, row and column of the table.</summary>
    private static IEnumerable<string> KeysShown(string jurisdiction) =>
        KeyPattern().Matches(Page).Select(m => m.Groups[1].Value)
            .Concat(ToolComparison.Rows.Select(r => "Cmp" + r))
            .Concat(ToolComparison.Columns.Select(c => "CmpCol" + c))
            .Concat(ToolComparison.Rows.SelectMany(r => ToolComparison.Columns.Select(c => ToolComparison.CellKey(r, c))))
            .Concat(ToolComparison.GovernmentSources(jurisdiction).Select(s => s.LabelKey))
            .Distinct();

    /// <summary>What a key shows on a province's site: the Québec text when there is one, else the shared one.</summary>
    private static string Shown(Dictionary<string, string> texts, string key, string jurisdiction) =>
        jurisdiction == "QC" && texts.TryGetValue(key + "__QC", out var quebec) ? quebec : texts[key];

    [Theory]
    [InlineData("SharedResource.resx")]
    [InlineData("SharedResource.fr.resx")]
    public void Every_text_exists_and_each_province_sees_only_its_own(string file)
    {
        var texts = Texts(file);
        foreach (var jurisdiction in new[] { "ON", "QC" })
        {
            foreach (var key in KeysShown(jurisdiction))
            {
                Assert.True(texts.ContainsKey(key), $"{key} missing in {file}");
                var text = Shown(texts, key, jurisdiction);
                if (jurisdiction == "QC") Assert.DoesNotContain("Ontario", text);
                else
                {
                    Assert.DoesNotContain("Québec", text);
                    Assert.DoesNotContain("CNESST", text);
                }
            }
        }
    }

    [Theory]
    [InlineData("SharedResource.resx")]
    [InlineData("SharedResource.fr.resx")]
    public void No_product_is_named_and_nothing_promises_compliance(string file)
    {
        var texts = Texts(file);
        var shown = new[] { "ON", "QC" }.SelectMany(j => KeysShown(j).Select(k => Shown(texts, k, j))).ToList();
        foreach (var text in shown)
        {
            foreach (var product in Products) Assert.DoesNotContain(product, text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotMatch(new Regex(@"\b(compliant|conforme|100 ?%|guarantees? (that )?you|approuvé|approved)\b", RegexOptions.IgnoreCase), text);
        }
        // The page says plainly that it is not advice and that a consultant gives what Complice does not.
        Assert.Contains(file.Contains(".fr.") ? "non des avis juridiques" : "not legal advice", texts["PrNotAdvice"]);
        Assert.Contains(file.Contains(".fr.") ? "ce que Complice ne fait pas" : "which Complice does not", texts["PrBetterConsultant"]);
        Assert.Contains(file.Contains(".fr.") ? "gratuits et officiels" : "free and official", texts["PrBetterGov"]);
    }

    [Fact]
    public void Every_government_source_is_an_official_page_of_its_own_province()
    {
        Assert.All(ToolComparison.GovernmentSources("QC"), s => Assert.StartsWith("https://www.cnesst.gouv.qc.ca/", s.Url));
        Assert.All(ToolComparison.GovernmentSources("ON"), s => Assert.StartsWith("https://www.ontario.ca/", s.Url));
        Assert.NotEmpty(ToolComparison.GovernmentSources("QC"));
        Assert.NotEmpty(ToolComparison.GovernmentSources("ON"));
        Assert.Contains("ToolComparison.GovernmentSources(jurisdiction)", Page);
    }

    [Fact]
    public void No_contract_says_what_the_terms_and_the_stripe_portal_do()
    {
        // The Stripe Customer Portal cancels at the end of the period, never at once (scripts/stripe-setup.ps1).
        var stripe = File.ReadAllText(Path.Combine(Root(), "scripts", "stripe-setup.ps1"));
        Assert.Contains("features[subscription_cancel][enabled]=true", stripe);
        Assert.Contains("features[subscription_cancel][mode]=at_period_end", stripe);

        // The terms (section 4) say the same in both languages.
        var termsEn = WebFile("Pages", "Legal", "_TermsEn.cshtml");
        var termsFr = WebFile("Pages", "Legal", "_TermsFr.cshtml");
        Assert.Contains("You can cancel at any time from the billing page. The paid plan stays active until the end of the month or year already paid, then the account moves to the free plan.", termsEn);
        Assert.Contains("Vous pouvez annuler en tout temps depuis la page de facturation. Le forfait payant reste actif jusqu'à la fin du mois ou de l'année déjà payés, puis le compte passe au forfait gratuit.", termsFr);
        Assert.Contains("at least 30 days before a new price applies", termsEn);

        var en = Texts("SharedResource.resx");
        var fr = Texts("SharedResource.fr.resx");
        Assert.Contains("until the end of the month or year already paid", en["PrNoContractCancel"]);
        Assert.Contains("moves to the free plan", en["PrNoContractCancel"]);
        Assert.Contains("jusqu'à la fin du mois ou de l'année déjà payés", fr["PrNoContractCancel"]);
        Assert.Contains("passe ensuite au forfait gratuit", fr["PrNoContractCancel"]);
        Assert.Contains("not refunded, except where the law requires it", en["PrNoContractRefund"]);
        Assert.Contains("at least 30 days", en["PrNoContractRefund"]);
        Assert.Contains("ne sont pas remboursés, sauf si la loi l'exige", fr["PrNoContractRefund"]);

        // The billing page's name in the menu is the one the page tells owners to open.
        Assert.Contains($"the {en["NavBilling"]} page", en["PrNoContractCancel"]);
        Assert.Contains($"la page {fr["NavBilling"]}", fr["PrNoContractCancel"]);
        Assert.Contains($"the {en["NavAccount"]} page", en["PrNoContractExport"]);
        Assert.Contains($"la page {fr["NavAccount"]}", fr["PrNoContractExport"]);

        // Yearly is ten months, as the terms say; the trial length and the prices come from the code and the shared texts.
        Assert.Contains("A yearly plan costs ten times the monthly price.", termsEn);
        Assert.Contains("ten months", en["PrNoContractMonthYear"]);
        Assert.Contains("dix mois", fr["PrNoContractMonthYear"]);
        Assert.Equal(14, PlanInfo.TrialDays);
        Assert.Contains("PlanInfo.TrialDays", Page);
        foreach (var key in new[] { "PriceEssentials", "PricePlus", "PriceEssentialsYearly", "PricePlusYearly", "PriceOnePolicy", "PriceAllPolicies" })
            Assert.Contains(key, Page);
    }

    [Fact]
    public void The_table_fits_a_small_screen_and_the_page_is_found()
    {
        // At 360 px the table scrolls inside its own box instead of widening the page (tools/browser/scan.mjs).
        Assert.Contains("<div class=\"table-responsive\" tabindex=\"0\" role=\"region\"", Page);   // keyboard users can scroll it too (axe)
        Assert.Equal("Complice", ToolComparison.Columns[0]);   // QA2-008: in view on a phone without swiping
        Assert.Contains("@page \"/pricing\"", Page);
        Assert.Contains("/pricing", Complice.Core.Seo.Sitemap.CommonPaths);   // in each province's sitemap (docs/seo)
        Assert.Contains("asp-page=\"/Pricing\"", WebFile("Pages", "Index.cshtml"));
        Assert.Contains("asp-page=\"/Pricing\"", WebFile("Pages", "Shared", "_Layout.cshtml"));
    }

    [GeneratedRegex("T\\[\"([A-Za-z_]+)\"\\s*[,\\]]")]
    private static partial Regex KeyPattern();
}
