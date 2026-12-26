using System.Xml.Linq;

namespace Complice.Tests;

/// <summary>
/// Pilot ads review (docs/qa/fr-review-pilot-ads-2026-12-25.md): the January ads land on /fr/pilot, so that page says
/// what the ads promise. M1 what Complice does (the ads' features, in the home page's wording), S1 no credit card and
/// 3 places in the intro a phone shows first, S2 an apply button under the intro, S4 and S5 the reply time, S3 one
/// name for the programme on the page and in the terms.
/// </summary>
public class PilotAdsMatchTests
{
    private static string Root()
    {
        var dir = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(dir, "Complice.slnx")) && !Directory.Exists(Path.Combine(dir, "src", "Complice.Web")))
            dir = Path.GetDirectoryName(dir)!;
        return dir;
    }

    private static string File_(params string[] parts) => File.ReadAllText(Path.Combine([Root(), .. parts]));

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Parse(File_("src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string)d.Element("value")!);

    private static readonly Dictionary<string, string> En = Texts("SharedResource.resx");
    private static readonly Dictionary<string, string> Fr = Texts("SharedResource.fr.resx");

    [Fact]
    public void The_page_says_what_the_ads_sell()
    {
        var page = File_("src", "Complice.Web", "Pages", "Pilot.cshtml");
        Assert.True(page.IndexOf("PilotIntro", StringComparison.Ordinal) < page.IndexOf("PilotWhat", StringComparison.Ordinal));
        Assert.True(page.IndexOf("PilotWhat", StringComparison.Ordinal) < page.IndexOf("PilotWhoTitle", StringComparison.Ordinal));
        foreach (var words in new[] { "règles du Québec qui peuvent s'appliquer", "sources officielles", "plan d'action", "programme de prévention",
                     "sur son téléphone", "sans compte", "trousse d'accueil", "formations à renouveler", "cahier de preuves" })
            Assert.Contains(words, Fr["PilotWhat__QC"]);
        Assert.Contains("règles de l'Ontario", Fr["PilotWhat"]);
        Assert.DoesNotContain("Québec", Fr["PilotWhat"] + En["PilotWhat"]);
        Assert.DoesNotContain("Ontario", Fr["PilotWhat__QC"] + En["PilotWhat__QC"]);
        Assert.Contains("Québec rules that may apply", En["PilotWhat__QC"]);
        foreach (var text in new[] { Fr["PilotWhat"], Fr["PilotWhat__QC"] })
        {
            Assert.DoesNotContain(" :", text);
            Assert.Contains("\u00a0:", text);
            Assert.DoesNotContain("conforme", text);
        }
    }

    [Fact]
    public void The_intro_repeats_no_card_and_three_places_and_offers_to_apply()
    {
        foreach (var key in new[] { "PilotIntro", "PilotIntro__QC" })
        {
            Assert.EndsWith("Aucune carte de crédit. Il y a 3 places.", Fr[key]);
            Assert.EndsWith("No credit card. There are 3 places.", En[key]);
        }
        var page = File_("src", "Complice.Web", "Pages", "Pilot.cshtml");
        Assert.Contains("<a href=\"#apply\" class=\"btn btn-primary\" data-pilot-apply-top>@T[\"PilotBannerLink\"]</a>", page);
        Assert.Contains("@if (Model.Open && !Model.Sent)", page);
    }

    [Fact]
    public void The_reply_time_is_the_same_on_the_page_and_after_applying()
    {
        Assert.Contains("d'ici 3 jours ouvrables", Fr["PilotSelection"]);
        Assert.Contains("d'ici 3 jours ouvrables, que votre entreprise soit retenue ou non", Fr["PilotSent"]);
        Assert.Contains("within 3 business days", En["PilotSelection"]);
        Assert.Contains("within 3 business days, whether or not your business is chosen", En["PilotSent"]);
    }

    [Fact]
    public void The_programme_has_one_name_on_the_page_and_in_the_terms()
    {
        Assert.Contains("appel de fin du programme pilote", Fr["PilotCertificate"]);
        var terms = File_("docs", "marketing", "pilot-terms.md");
        Assert.DoesNotContain("projet pilote", System.Text.RegularExpressions.Regex.Replace(terms, @"\s+", " "));
        Assert.DoesNotContain("projet pilote", string.Join(" ", Fr.Values));
    }
}
