using Complice.Core.Guides;

namespace Complice.Tests;

/// <summary>"(en anglais)" shows only next to a source that is really in English (product review 2026-12-15).</summary>
public class GuideSourceLanguageTests
{
    [Fact]
    public void A_french_page_without_a_separate_french_address_is_not_marked_english()
    {
        var cnesst = new GuideSource("CNESST", "CNESST", "https://www.cnesst.gouv.qc.ca/fr/prevention-securite/harcelement", null);
        Assert.False(cnesst.EnglishOnly("fr"));
    }

    [Fact]
    public void An_english_page_is_marked_for_french_readers_only()
    {
        var guide = new GuideSource("Guide", "Guide", "https://www.cnesst.gouv.qc.ca/en/client-services/complaints", null);
        Assert.True(guide.EnglishOnly("fr"));
        Assert.False(guide.EnglishOnly("en"));
        Assert.False(guide with { UrlFr = "https://www.cnesst.gouv.qc.ca/fr/services/plaintes" } is { } withFr && withFr.EnglishOnly("fr"));
    }

    /// <summary>QA 2026-12-26: the Commission's French pages were labelled "(en anglais)": their address has no /fr/.</summary>
    [Theory]
    [InlineData("https://www.cai.gouv.qc.ca/protection-renseignements-personnels", false)]
    [InlineData("https://www.quebec.ca/culture/langue-francaise", false)]
    [InlineData("https://www.quebec.ca/en/employment", true)]
    [InlineData("https://www.cnesst.gouv.qc.ca/en/working-conditions", true)]
    [InlineData("https://www.ontario.ca/page/posters-required-workplace", true)]
    public void Quebec_government_pages_are_French_unless_the_address_says_en(string url, bool english) =>
        Assert.Equal(english, new GuideSource("A", "B", url, null).EnglishOnly("fr"));
}
