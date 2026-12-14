using System.Text;
using System.Text.RegularExpressions;
using Complice.Core.Data;
using Complice.Core.Posters;
using Complice.Core.Rules;

namespace Complice.Tests;

/// <summary>The printable poster pack (roadmap #36). No database.</summary>
public class PosterPackTests
{
    private static readonly PosterPackLabels Labels = new()
    {
        Title = "Trousse d'affichage", PreparedOn = "Préparé le 13 décembre 2026", HowTo = "Comment utiliser cette trousse",
        Steps = ["Une page par affiche.", "Balayez le code QR."], NotCopies = "Pas les affiches elles-mêmes.", Contents = "Ce qu'il faut afficher",
        None = "Aucune affiche.", Why = "Pourquoi", Where = "Où", Get = "Télécharger", OwnDocument = "Votre document.",
        OfficialSource = "Source officielle", Sources = "Sources officielles", Status = "Votre statut :", Disclaimer = "Pas un avis juridique.",
        Page = "Page", Of = "de",
    };

    private static Poster Poster(string code, string obligation, string? url) => new()
    {
        PosterCode = code, ObligationCode = obligation, TitleEn = code, TitleFr = "Affiche " + code,
        HintEn = "Where workers see it", HintFr = "Là où le personnel la voit", SourceUrlEn = url,
    };

    private static Obligation Obligation(string code, params ObligationSource[] sources) => new()
    {
        ObligationCode = code, TitleEn = code, TitleFr = "Obligation " + code, SummaryEn = "Summary.", SummaryFr = "Résumé.", Sources = sources,
    };

    [Fact]
    public void Each_poster_gets_its_reason_sources_and_a_link_to_the_official_version_or_the_source()
    {
        var rows = new[]
        {
            new PosterRow(Poster("ohs", "ohs_poster", "https://www.ontario.ca/page/posters-required-workplace"), null),
            new PosterRow(Poster("policy", "harassment_policy", null),
                new PosterRecord { PosterRecordId = 1, PosterCode = "policy", IsPosted = true, PostedOn = new DateTime(2026, 12, 1) }),
        };
        var obligations = new[]
        {
            Obligation("ohs_poster", new ObligationSource(1, 1, "OHSA s. 25", "LSST art. 25", "https://www.ontario.ca/laws/statute/90o01", "https://www.ontario.ca/fr/lois/loi/90o01")),
            Obligation("harassment_policy",
                new ObligationSource(2, 2, "Second", "Seconde", "https://example.gc.ca/2", null),
                new ObligationSource(2, 1, "First", "Première", "https://example.gc.ca/1", null)),
        };

        var items = PosterPackDocument.Items(rows, obligations, "fr", r => r.IsPosted ? "Affichée" : "Non notée");

        Assert.Equal(["Affiche ohs", "Affiche policy"], items.Select(i => i.Title));
        Assert.Equal("Obligation ohs_poster. Résumé.", items[0].Why);
        Assert.Equal("https://www.ontario.ca/fr/lois/loi/90o01", items[0].Sources.Single().Url);   // French page when there is one
        Assert.Equal(("https://www.ontario.ca/page/posters-required-workplace", "https://www.ontario.ca/page/posters-required-workplace"),
            (items[0].DownloadUrl, items[0].QrUrl));
        Assert.Equal((false, "Non notée"), (items[0].IsPosted, items[0].StatusText));

        // The business's own document: nothing to download, the QR code opens the first official source.
        Assert.Null(items[1].DownloadUrl);
        Assert.Equal("https://example.gc.ca/1", items[1].QrUrl);
        Assert.Equal(["Première", "Seconde"], items[1].Sources.Select(s => s.Title));
        Assert.Equal((true, "Affichée"), (items[1].IsPosted, items[1].StatusText));
    }

    [Fact]
    public void Prints_a_cover_then_one_page_per_poster_with_a_qr_code()
    {
        var items = new[]
        {
            new PosterPackItem("Affiche sur la santé et la sécurité", "Obligation. Résumé.",
                [new PosterPackSource("LSST", "https://www.ontario.ca/fr/lois/loi/90o01")], "Là où le personnel la voit.",
                "https://www.ontario.ca/page/posters-required-workplace", "https://www.ontario.ca/page/posters-required-workplace", false, "Non notée"),
            new PosterPackItem("Votre politique", "", [], "Affichez-la.", null, null, true, "Affichée depuis le 1 décembre 2026"),
        };

        var pdf = PosterPackDocument.Generate(new PosterPackContent("Bistro Lumière inc.", "Ontario", Labels, items));

        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
        Assert.Equal(3, PageCount(pdf));
        Assert.Contains("/Image", Encoding.Latin1.GetString(pdf));
    }

    [Fact]
    public void Prints_only_the_cover_when_no_poster_applies()
    {
        var pdf = PosterPackDocument.Generate(new PosterPackContent("Bistro Lumière inc.", "Québec", Labels, []));

        Assert.Equal(1, PageCount(pdf));
    }

    [Fact]
    public void The_qr_code_is_a_png()
    {
        var png = PosterPackDocument.QrPng("https://www.cnesst.gouv.qc.ca/fr");
        Assert.Equal([0x89, 0x50, 0x4E, 0x47], png.Take(4));
    }

    private static int PageCount(byte[] pdf) =>
        Regex.Matches(Encoding.Latin1.GetString(pdf), @"/Type\s*/Page(?![s\w])").Count;
}

/// <summary>The pack built from the real rules of each province.</summary>
public class PosterPackRulesTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly ObligationData _obligations = new(Connections);

    private async Task<IReadOnlyList<PosterPackItem>> ItemsAsync(string jurisdiction, Dictionary<string, string> answers, string culture)
    {
        var applicable = await _obligations.ForAnswersAsync(jurisdiction, answers);
        var posters = await new PosterData(Connections, _obligations).PostersAsync(jurisdiction);
        var snapshot = PosterData.Snapshot(posters, applicable.Select(o => o.ObligationCode), []);
        return PosterPackDocument.Items(snapshot.Rows, applicable, culture, _ => "");
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public async Task Every_Ontario_page_has_a_reason_an_official_source_and_a_qr_code(string culture)
    {
        var items = await ItemsAsync("ON", new()
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        }, culture);

        Assert.Contains(items, i => i.Title is "Your workplace harassment policy" or "Votre politique sur le harcèlement au travail");
        Assert.All(items, i =>
        {
            Assert.NotEmpty(i.Why);
            Assert.NotEmpty(i.Sources);
            Assert.NotNull(i.QrUrl);
        });
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public async Task Every_Quebec_page_points_to_Quebec_sources_only(string culture)
    {
        var items = await ItemsAsync("QC", new()
        {
            ["all_in_province"] = "yes", ["headcount"] = "n10_19", ["sector"] = "retail", ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "no",
        }, culture);

        Assert.Contains(items, i => i.Title is "Your harassment prevention policy" or "Votre politique de prévention du harcèlement");
        Assert.All(items, i =>
        {
            Assert.NotEmpty(i.Why);
            Assert.NotNull(i.QrUrl);
            Assert.All(i.Sources.Select(s => s.Url).Append(i.QrUrl!), url => Assert.DoesNotContain("ontario.ca", url));
        });
    }
}
