using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Complice.Tests;

/// <summary>
/// Roadmap #78: the terms and the disclaimer, written without a lawyer (owner decision 2026-12-14). The notice where
/// people pay says "information and tools, not legal advice" and always shows; both languages keep the same sections.
/// </summary>
public class LegalTextsTests
{
    private static string WebFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "Complice.Web");
    }

    private static string Value(string file, string key) =>
        (string)XDocument.Load(Path.Combine(WebFolder(), "Resources", file)).Root!.Elements("data")
            .Single(d => (string)d.Attribute("name")! == key).Element("value")!;

    private static string Page(params string[] path) => File.ReadAllText(Path.Combine([WebFolder(), "Pages", .. path]));

    [Fact]
    public void The_notice_no_longer_mentions_a_lawyer_and_always_shows()
    {
        Assert.Equal("Complice gives information and tools, not legal advice. Read our terms before you buy.", Value("SharedResource.resx", "LegalDraft"));
        Assert.Equal("Complice donne de l'information et des outils, et non des conseils juridiques. Lisez nos conditions avant d'acheter.", Value("SharedResource.fr.resx", "LegalDraft"));
        foreach (var page in new[] { Page("Shared", "_LegalPending.cshtml"), Page("Legal", "_LegalHeader.cshtml") })
        {
            Assert.Contains("T[\"LegalDraft\"]", page);
            Assert.DoesNotContain("Reviewed", Regex.Replace(page, @"@\*.*?\*@", "", RegexOptions.Singleline));
        }
    }

    [Fact]
    public void New_acceptances_record_the_new_terms_version()
    {
        // The test project does not reference the web project: read the date from the source.
        Assert.Contains("Updated = new(2026, 12, 14);", File.ReadAllText(Path.Combine(WebFolder(), "Legal", "LegalInfo.cs")));
    }

    [Theory]
    [InlineData("_TermsEn.cshtml", "_TermsFr.cshtml")]
    [InlineData("_DisclaimerEn.cshtml", "_DisclaimerFr.cshtml")]
    public void Both_languages_have_the_same_sections(string en, string fr)
    {
        static string[] Headings(string text) => Regex.Matches(text, @"<h[23][^>]*>(\d+(\.\d)?)\.?").Select(m => m.Groups[1].Value).ToArray();
        static int Items(string text) => Regex.Matches(text, "<li>").Count;
        var english = Page("Legal", en);
        var french = Page("Legal", fr);
        Assert.Equal(Headings(english), Headings(french));
        Assert.Equal(Items(english), Items(french));
    }

    [Fact]
    public void The_terms_keep_the_clauses_that_protect_complice()
    {
        var en = Page("Legal", "_TermsEn.cshtml");
        var fr = Page("Legal", "_TermsFr.cshtml");

        // Other pages and docs link to these section numbers (Terms §4, §9 and the "liability" anchor).
        Assert.Contains("<h2 class=\"h5\">4. Plans, trial and payment</h2>", en);
        Assert.Contains("id=\"liability\">9. No guarantee, limitation of liability and indemnity", en);
        Assert.Contains("id=\"liability\">9. Aucune garantie, limitation de responsabilité et indemnisation", fr);

        foreach (var phrase in new[]
        {
            "not legal advice", "lawyer-client relationship", "No one at Complice acts as your lawyer",
            "Your business alone is responsible for its compliance", "“as is”", "make your business compliant",
            "to the extent permitted", "article 1474", "12 months before the claim", "punitive damages", "fines, penalties",
            "agrees to indemnify Complice", "Report a problem", "within a reasonable time", "part of your contract",
            "Severability", "Entire agreement", "Both versions have the same value",
        })
            Assert.Contains(phrase, en);

        foreach (var phrase in new[]
        {
            "non des conseils juridiques", "relation avocat-client", "seule responsable de sa conformité", "«\u00a0tels quels\u00a0»",
            "rendra votre entreprise conforme", "dans la mesure permise", "article 1474", "12 mois précédant la réclamation",
            "punitifs", "s'engage à indemniser Complice", "Signaler un problème", "délai raisonnable",
            "fait partie de votre contrat", "Divisibilité", "Intégralité de l'entente", "Les deux versions ont la même valeur",
        })
            Assert.Contains(phrase, fr, StringComparison.OrdinalIgnoreCase);
    }
}
