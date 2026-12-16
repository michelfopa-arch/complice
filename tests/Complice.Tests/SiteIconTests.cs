using System.Buffers.Binary;
using System.Text.RegularExpressions;
using Complice.Core.Seo;

namespace Complice.Tests;

/// <summary>The browser tab icon per province (roadmap #98). Reads the web project's files; no database.</summary>
public class SiteIconTests
{
    private static readonly string WebRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Complice.Web"));
    private static string Layout => File.ReadAllText(Path.Combine(WebRoot, "Pages", "Shared", "_Layout.cshtml"));
    private static string File_(string servedPath) => Path.Combine(WebRoot, "wwwroot", servedPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

    [Theory]
    [InlineData("QC", "/icons/qc/", "#a4461f")]
    [InlineData("qc", "/icons/qc/", "#a4461f")]
    [InlineData("ON", "/icons/on/", "#0f6e6a")]
    [InlineData("XX", "/icons/on/", "#0f6e6a")]   // any other host falls back to Ontario, as RequestJurisdiction does
    public void Each_province_gets_its_own_icons_and_bar_colour(string jurisdiction, string folder, string colour)
    {
        var icons = SiteIcons.For(jurisdiction);
        Assert.Equal(folder + "icon.svg", icons.Svg);
        Assert.Equal(folder + "favicon.ico", icons.Ico);
        Assert.Equal(folder + "apple-touch-icon.png", icons.AppleTouch);
        Assert.Equal(colour, icons.ThemeColor);
    }

    [Theory]
    [InlineData("QC")]
    [InlineData("ON")]
    public void The_icon_files_exist_in_the_province_colour(string jurisdiction)
    {
        var icons = SiteIcons.For(jurisdiction);
        var svg = File.ReadAllText(File_(icons.Svg));
        Assert.StartsWith("<svg xmlns=\"http://www.w3.org/2000/svg\"", svg);
        Assert.Contains($"fill=\"{icons.ThemeColor}\"", svg);
        Assert.Contains("stroke=\"#fff\"", svg);   // the white check of the header mark

        // favicon.ico: an icon file (type 1) with a 16 and a 32 px image, each a PNG.
        var ico = File.ReadAllBytes(File_(icons.Ico));
        Assert.Equal(0, BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(0)));
        Assert.Equal(1, BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(2)));
        var count = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(4));
        var sizes = new List<int>();
        for (var i = 0; i < count; i++)
        {
            var entry = 6 + 16 * i;
            var offset = (int)BinaryPrimitives.ReadUInt32LittleEndian(ico.AsSpan(entry + 12));
            var (width, height) = PngSize(ico.AsSpan(offset));
            Assert.Equal(ico[entry] == 0 ? 256 : ico[entry], width);
            Assert.Equal(width, height);
            sizes.Add(width);
        }
        Assert.Equal([16, 32], sizes.Order());

        // The phone's home screen icon: 180 x 180.
        Assert.Equal((180, 180), PngSize(File.ReadAllBytes(File_(icons.AppleTouch))));
    }

    [Fact]
    public void The_theme_colours_are_the_brand_colours_of_the_stylesheet()
    {
        var css = File.ReadAllText(Path.Combine(WebRoot, "wwwroot", "css", "site.css"));
        Assert.Matches(@":root\s*\{\s*--brand:\s*" + Regex.Escape(SiteIcons.Ontario.ThemeColor) + ";", css);
        Assert.Matches(@":root\[data-province=""qc""\]\s*\{\s*--brand:\s*" + Regex.Escape(SiteIcons.Quebec.ThemeColor) + ";", css);
    }

    [Fact]
    public void The_layout_links_the_icons_of_the_request_province()
    {
        var layout = Layout;
        Assert.Contains("SiteIcons.For(RequestJurisdiction.Get(Context))", layout);
        Assert.Contains("<link rel=\"icon\" href=\"@icons.Ico\" sizes=\"32x32\" />", layout);
        Assert.Contains("<link rel=\"icon\" href=\"@icons.Svg\" type=\"image/svg+xml\" />", layout);
        Assert.Contains("<link rel=\"apple-touch-icon\" href=\"@icons.AppleTouch\" />", layout);
        Assert.Contains("<meta name=\"theme-color\" content=\"@icons.ThemeColor\" />", layout);
        Assert.DoesNotContain("manifest", layout);   // no web manifest until pilots show owners saving the app to their phone
    }

    [Fact]
    public void The_root_favicon_answers_with_the_province_file_not_the_template_icon()
    {
        Assert.False(File.Exists(Path.Combine(WebRoot, "wwwroot", "favicon.ico")), "the ASP.NET template icon is back at the root");
        var program = File.ReadAllText(Path.Combine(WebRoot, "Program.cs"));
        var rewrite = program.IndexOf("context.Request.Path == \"/favicon.ico\"", StringComparison.Ordinal);
        Assert.True(rewrite > 0, "/favicon.ico is not rewritten to the province's file");
        Assert.Contains("SiteIcons.For(RequestJurisdiction.Get(context)).Ico", program);
        // After the province is known, before the static files are matched.
        Assert.True(program.IndexOf("RequestJurisdiction.ItemKey] =", StringComparison.Ordinal) < rewrite);
        Assert.True(rewrite < program.IndexOf("app.UseRouting()", StringComparison.Ordinal));
    }

    [Fact]
    public void The_sign_in_tab_does_not_say_Complice_twice()
    {
        var page = File.ReadAllText(Path.Combine(WebRoot, "Pages", "Account", "SignIn.cshtml"));
        Assert.Contains("T[\"SignInTabTitle\"]", page);
        foreach (var (file, title) in new[] { ("SharedResource.resx", "Sign in"), ("SharedResource.fr.resx", "Connexion") })
        {
            var resx = File.ReadAllText(Path.Combine(WebRoot, "Resources", file));
            Assert.Contains($"<data name=\"SignInTabTitle\" xml:space=\"preserve\">\n    <value>{title}</value>", resx.ReplaceLineEndings("\n"));
            Assert.Equal($"{title} · Complice", SeoRules.PageTitle(title));
        }
    }

    private static (int Width, int Height) PngSize(ReadOnlySpan<byte> png)
    {
        Assert.True(png[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }), "not a PNG");
        return ((int)BinaryPrimitives.ReadUInt32BigEndian(png[16..]), (int)BinaryPrimitives.ReadUInt32BigEndian(png[20..]));
    }
}
