using System.Text.RegularExpressions;
using Complice.Core.Email;

namespace Complice.Tests;

/// <summary>
/// Every email uses its province's brand colour, the same as the site (site.css --brand): a Québec email never shows
/// the Ontario teal (the Québec signing email once had a teal "Lire et signer" button).
/// </summary>
public class EmailBrandTests
{
    private static string Web()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, "src", "Complice.Web");
    }

    private static string Brand(string selector)
    {
        var css = File.ReadAllText(Path.Combine(Web(), "wwwroot", "css", "site.css"));
        // The block for this selector that sets --brand (site.css has other :root blocks).
        var block = Regex.Matches(css, @"(?m)^" + Regex.Escape(selector) + @"[^}]*\}").Select(m => m.Value).Single(b => b.Contains("--brand:"));
        return Regex.Match(block, @"--brand:\s*(#[0-9a-fA-F]{6})").Groups[1].Value.ToLowerInvariant();
    }

    [Fact]
    public void Each_province_uses_the_site_colour()
    {
        Assert.Equal(Brand(":root {"), EmailBrand.Color("ON"));
        Assert.Equal(Brand(":root[data-province=\"qc\"] {"), EmailBrand.Color("QC"));
        Assert.NotEqual(EmailBrand.Ontario, EmailBrand.Color("QC"));
        Assert.DoesNotContain(EmailBrand.Ontario, EmailBrand.ButtonStyle("QC"));
        Assert.Contains(EmailBrand.Quebec, EmailBrand.ButtonStyle("QC"));
    }

    /// <summary>No email code writes a brand colour itself: each one asks EmailBrand with the business's or the site's province.</summary>
    [Fact]
    public void No_email_writes_a_province_colour_by_hand()
    {
        var hand = Directory.GetFiles(Web(), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(f => File.ReadAllText(f) is var text
                && (text.Contains(EmailBrand.Ontario, StringComparison.OrdinalIgnoreCase) || text.Contains(EmailBrand.Quebec, StringComparison.OrdinalIgnoreCase)
                    || text.Contains("#0b5653", StringComparison.OrdinalIgnoreCase) || text.Contains("#843513", StringComparison.OrdinalIgnoreCase)))
            .Select(Path.GetFileName)
            .ToList();
        Assert.True(hand.Count == 0, $"Use EmailBrand.Color(jurisdictionCode) instead of a colour in: {string.Join(", ", hand)}");
    }
}
