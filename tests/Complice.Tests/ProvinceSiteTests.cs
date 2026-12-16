using System.Xml.Linq;

namespace Complice.Tests;

/// <summary>
/// Each province has its own site (AD-5): a business's pages open only on its own province's site, and signing links
/// move to it. The guard is one middleware for all of /app; the browser paths check both directions.
/// </summary>
public class ProvinceSiteTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static string Web(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    [Fact]
    public void One_guard_runs_for_every_business_page_after_sign_in_is_read()
    {
        var program = Web("Program.cs");
        var guard = program.IndexOf("app.Use(Complice.Web.ProvinceSite.GuardAsync);", StringComparison.Ordinal);
        Assert.True(guard > program.IndexOf("app.UseAuthentication();", StringComparison.Ordinal));
        Assert.True(guard < program.IndexOf("app.UseAuthorization();", StringComparison.Ordinal));
        var site = Web("ProvinceSite.cs");
        Assert.Contains("parts[1].Equals(\"app\"", site);          // every /{language}/app page, the binder and exports included
        Assert.Contains("RequestJurisdiction.Get(context)", site);  // compared with the site the request came on
        Assert.Contains("profile.JurisdictionCode", site);         // the business's own province
        Assert.Contains("SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme)", site);   // this host only
        Assert.DoesNotContain("EndSessionsAsync", site);           // the session on the right site stays open
    }

    [Fact]
    public void Signing_links_move_to_their_business_s_site()
    {
        Assert.Contains("ProvinceSite.OtherSiteUrl(HttpContext, Link.JurisdictionCode) is { } site) return Redirect(site);", Web("Pages", "Sign.cshtml.cs"));
        Assert.Contains("ProvinceSite.OtherSiteUrl(HttpContext, Copy.Head.JurisdictionCode) is { } site) return Redirect(site);", Web("Pages", "SignContract.cshtml.cs"));
        // Never a redirect to the same host: no configured address, no redirect.
        Assert.Contains("if (!options.BaseUrls.TryGetValue(jurisdictionCode, out var baseUrl) || string.IsNullOrWhiteSpace(baseUrl)) return null;", Web("ProvinceSite.cs"));
    }

    [Fact]
    public void The_continue_link_stays_on_the_configured_site()
    {
        var page = Web("Pages", "OtherProvince.cshtml.cs");
        Assert.Contains("if (To is not (\"ON\" or \"QC\")) return NotFound();", page);
        Assert.Contains("p[0] == '/' && !p.StartsWith(\"//\", StringComparison.Ordinal) && !p.Contains('\\\\')", page);
        var view = Web("Pages", "OtherProvince.cshtml");
        Assert.Contains("ViewData[\"NoIndex\"] = true;", view);
    }

    [Theory]
    [InlineData("SharedResource.resx", "OtherProvinceTitle_ON", "Your business is registered in Ontario")]
    [InlineData("SharedResource.fr.resx", "OtherProvinceTitle_ON", "Votre entreprise est inscrite en Ontario")]
    [InlineData("SharedResource.fr.resx", "OtherProvinceTitle_QC", "Votre entreprise est inscrite au Québec")]
    [InlineData("SharedResource.fr.resx", "OtherProvinceContinue", "Continuer sur {0}")]
    public void The_page_names_the_province_in_both_languages(string file, string key, string text)
    {
        var texts = XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");
        Assert.Equal(text, texts[key]);
    }
}
