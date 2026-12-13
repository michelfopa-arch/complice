using System.Globalization;
using System.Text.RegularExpressions;

namespace Complice.Tests;

/// <summary>Icons and a brand colour per province (roadmap #34). Reads the web project's files; no database.</summary>
public class LookTests
{
    private static readonly string WebRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Complice.Web"));
    private static string SiteCss => File.ReadAllText(Path.Combine(WebRoot, "wwwroot", "css", "site.css"));
    private static string Sprite => File.ReadAllText(Path.Combine(WebRoot, "wwwroot", "lib", "bootstrap-icons", "icons.svg"));

    private static IEnumerable<(string Name, string Text)> Pages() =>
        Directory.EnumerateFiles(Path.Combine(WebRoot, "Pages"), "*.cshtml", SearchOption.AllDirectories)
            .Select(file => (Path.GetRelativePath(WebRoot, file), File.ReadAllText(file)));

    [Fact]
    public void The_layout_picks_the_colours_from_the_province_of_the_host()
    {
        var layout = File.ReadAllText(Path.Combine(WebRoot, "Pages", "Shared", "_Layout.cshtml"));
        Assert.Contains("RequestJurisdiction.Get(Context).ToLowerInvariant()", layout);
        Assert.Matches(@"<html [^>]*data-province=""@province""", layout);
    }

    [Theory]
    [InlineData(":root {", "#0f6e6a")]                         // Ontario keeps its teal
    [InlineData(":root[data-province=\"qc\"] {", "#a4461f")]   // Québec: terracotta
    public void Each_province_has_its_brand_colour_with_AA_contrast(string selector, string brand)
    {
        var colours = Variables(selector);
        Assert.Equal(brand, colours["--brand"]);
        Assert.True(Contrast(colours["--brand"], "#ffffff") >= 4.5, "white text on the brand colour");
        Assert.True(Contrast(colours["--brand-dark"], "#ffffff") >= 4.5, "white text on the hover colour");
        Assert.True(Contrast(colours["--brand"], colours["--brand-soft"]) >= 4.5, "brand text on the soft tint");
        Assert.True(Contrast(colours["--brand"], colours["--brand-panel"]) >= 4.5, "brand text on the panel");
    }

    [Fact]
    public void The_Quebec_colour_is_warm_and_not_a_government_blue()
    {
        var quebec = Variables(":root[data-province=\"qc\"] {");
        Assert.NotEqual(Variables(":root {")["--brand"], quebec["--brand"]);
        foreach (var name in new[] { "--brand", "--brand-dark" })
        {
            var hue = Hue(quebec[name]);
            Assert.True(hue < 60 || hue > 330, $"{name} {quebec[name]} has hue {hue:0}, not a warm colour");
        }
        // No government blue in the rules (Québec government #095797), and the Québec colour is set in one place only.
        Assert.DoesNotContain(Regex.Matches(SiteCss, "#095797", RegexOptions.IgnoreCase), m => !InComment(SiteCss, m.Index));
        Assert.Single(Regex.Matches(SiteCss, "#a4461f", RegexOptions.IgnoreCase).Where(m => !InComment(SiteCss, m.Index)));
    }

    [Fact]
    public void Every_icon_used_is_in_the_self_hosted_sprite_with_its_licence()
    {
        var symbols = Regex.Matches(Sprite, @"<symbol id=""([a-z0-9-]+)""").Select(m => m.Groups[1].Value).ToHashSet();
        var used = Pages().SelectMany(page => Regex.Matches(page.Text, @"<icon name=""([^""]+)""").Select(m => (page.Name, Icon: m.Groups[1].Value))).ToList();
        Assert.NotEmpty(used);
        Assert.Empty(used.Where(u => !symbols.Contains(u.Icon)).Select(u => $"{u.Name}: {u.Icon}"));
        Assert.Contains("MIT", File.ReadAllText(Path.Combine(WebRoot, "wwwroot", "lib", "bootstrap-icons", "LICENSE")));
        // The sprite loads nothing itself.
        Assert.DoesNotMatch(@"<(image|script|use)\b|href=|url\(", Sprite);
    }

    [Fact]
    public void No_page_loads_a_style_script_font_or_icon_from_another_site()
    {
        var problems = new List<string>();
        foreach (var (name, text) in Pages())
        {
            foreach (Match tag in Regex.Matches(text, @"<(link|script|img|use|source)\b[^>]*>"))
                if (Regex.IsMatch(tag.Value, @"(src|href)=""(https?:)?//")) problems.Add($"{name}: {tag.Value}");
        }
        if (Regex.IsMatch(SiteCss, @"@import|url\(\s*[""']?(https?:)?//")) problems.Add("site.css loads from another site");
        Assert.Empty(problems);
    }

    [Fact]
    public void Icons_are_hidden_from_screen_readers_unless_labelled()
    {
        var helper = File.ReadAllText(Path.Combine(WebRoot, "Icons", "IconTagHelper.cs"));
        Assert.Contains("\"aria-hidden\", \"true\"", helper);
        Assert.Contains("\"aria-label\", Label", helper);
        // A label, when given, comes from the resources so it exists in both languages.
        foreach (var (name, text) in Pages())
            foreach (Match label in Regex.Matches(text, @"<icon [^>]*label=""([^""]*)"""))
                Assert.StartsWith("@T[", label.Groups[1].Value);
    }

    private static Dictionary<string, string> Variables(string selector)
    {
        // The rule block for this selector that sets the brand variables (site.css has other :root blocks).
        var css = SiteCss;
        var block = Regex.Matches(css, @"(?m)^" + Regex.Escape(selector) + @"[^}]*\}")
            .Select(m => m.Value).Single(b => b.Contains("--brand:"));
        return Regex.Matches(block, @"(--brand[a-z-]*):\s*(#[0-9a-fA-F]{6})").ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value.ToLowerInvariant());
    }

    private static bool InComment(string css, int index) => css.LastIndexOf("/*", index, StringComparison.Ordinal) > css.LastIndexOf("*/", index, StringComparison.Ordinal);

    private static double[] Rgb(string hex) =>
        [.. Enumerable.Range(0, 3).Select(i => int.Parse(hex.AsSpan(1 + 2 * i, 2), NumberStyles.HexNumber) / 255.0)];

    private static double Luminance(string hex)
    {
        var c = Rgb(hex).Select(v => v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4)).ToArray();
        return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2];
    }

    private static double Contrast(string a, string b)
    {
        double la = Luminance(a), lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Hue(string hex)
    {
        var (r, g, b) = (Rgb(hex)[0], Rgb(hex)[1], Rgb(hex)[2]);
        double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
        if (d == 0) return 0;
        var h = max == r ? (g - b) / d % 6 : max == g ? (b - r) / d + 2 : (r - g) / d + 4;
        return (h * 60 + 360) % 360;
    }
}
