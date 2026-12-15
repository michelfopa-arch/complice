using Complice.Core.Jurisdictions;
using Complice.Core.Seo;

namespace Complice.Tests;

/// <summary>
/// Links sent to employees (signing) and to a closing owner (download) use the business's own province site, never the
/// address the owner is on: a Québec employee never gets an Ontario link (CLAUDE.md: Québec content never comes from the
/// Ontario domain).
/// </summary>
public class ProvinceLinkTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    [Fact]
    public void Origin_is_the_business_province_site_whatever_the_request()
    {
        var options = new JurisdictionOptions();
        options.BaseUrls["QC"] = "https://complicequebec.ca";
        options.BaseUrls["ON"] = "https://compliceontario.ca/";

        Assert.Equal("https://complicequebec.ca", SeoRules.Origin(options, "QC", "https://compliceontario.ca"));
        Assert.Equal("https://compliceontario.ca", SeoRules.Origin(options, "ON", "https://complicequebec.ca"));
        Assert.Equal("https://localhost:7180", SeoRules.Origin(new JurisdictionOptions(), "QC", "https://localhost:7180"));
    }

    [Fact]
    public void The_signing_page_never_shows_the_owner_menu()
    {
        var layout = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "Shared", "_Layout.cshtml"));
        Assert.Contains("var employeeView = currentPage is \"/Sign\";", layout);
        var minimal = layout.IndexOf("@if (employeeView)", StringComparison.Ordinal);
        var full = layout.IndexOf("navbar-expand-xxl", StringComparison.Ordinal);
        Assert.True(minimal > 0 && minimal < full, "The employee header must come before, and replace, the full menu.");
        var block = layout[minimal..full];
        Assert.DoesNotContain("NavDashboard", block);
        Assert.DoesNotContain("asp-page", block);
    }

    [Fact]
    public void No_app_page_builds_an_emailed_link_from_the_request_host()
    {
        var app = Path.Combine(Root(), "src", "Complice.Web", "Pages", "App");
        foreach (var file in Directory.GetFiles(app, "*.cs"))
        {
            var source = File.ReadAllText(file);
            Assert.False(source.Contains("Request.Host}/{language}/sign/") || source.Contains("Request.Host}/{culture}/sign/")
                || source.Contains("Request.Host}/{Current.PreferredCulture}/sign/") || source.Contains("Request.Host}/{Culture}/closed-download/"),
                $"{Path.GetFileName(file)} builds a signing or download link from the request host: use SiteLinks.");
        }
    }
}
