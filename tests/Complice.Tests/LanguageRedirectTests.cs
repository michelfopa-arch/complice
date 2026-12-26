using Complice.Core.Seo;

namespace Complice.Tests;

/// <summary>A short address typed from a flyer, a call or a video ("complicequebec.ca/pilot") opens the page in the visitor's language.</summary>
public class LanguageRedirectTests
{
    [Theory]
    [InlineData("/pilot", "fr", "/fr/pilot")]
    [InlineData("/pilot/", "en", "/en/pilot")]
    [InlineData("/guides/quebec-sick-days", "en", "/en/guides/quebec-sick-days")]
    [InlineData("/for-accountants", "fr", "/fr/for-accountants")]
    public void A_page_address_without_its_language_gets_one(string path, string language, string expected) =>
        Assert.Equal(expected, LanguageRedirect.For(path, language));

    [Theory]
    [InlineData("/")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("/fr/pilot")]
    [InlineData("/EN/pilot")]
    [InlineData("/wp-login.php")]
    [InlineData("/samples/qc/politique.pdf")]
    [InlineData("/_framework/blazor.js")]
    [InlineData("/health/commit")]
    [InlineData("/stripe/webhook")]
    [InlineData("/error")]
    [InlineData("/deploy-status")]
    public void Other_addresses_are_left_alone(string? path) => Assert.Null(LanguageRedirect.For(path, "fr"));

    [Fact]
    public void The_redirect_stays_on_the_same_site() =>
        Assert.StartsWith("/fr/", LanguageRedirect.For("//evil.example/path", "fr"));

    [Fact]
    public void An_unknown_language_gives_no_redirect() => Assert.Null(LanguageRedirect.For("/pilot", "de"));
}
