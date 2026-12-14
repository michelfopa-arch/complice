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

    /// <summary>
    /// QA2-002: the trial emails had a green button (#0f5c4c) that matched neither province, so the test above missed it.
    /// Any colour written in the app's code (emails are built there) must be a grey: text, borders, notes. A colour
    /// with a hue is a brand colour and comes from EmailBrand, whatever its value.
    /// </summary>
    [Fact]
    public void Email_code_writes_only_greys()
    {
        var coloured = Directory.GetFiles(Web(), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"#(?:[0-9a-fA-F]{6}|[0-9a-fA-F]{3})(?![0-9a-zA-Z_])")
                .Select(m => (File: Path.GetFileName(f), Colour: m.Value)))
            .Where(x => !IsGrey(x.Colour))
            .Select(x => $"{x.File} {x.Colour}")
            .ToList();
        Assert.True(coloured.Count == 0, $"Use EmailBrand.Color(jurisdictionCode) or a grey instead of: {string.Join(", ", coloured)}");

        // The check itself: the trial button's old green and both brand colours are caught, the text greys are not.
        Assert.False(IsGrey("#0f5c4c"));
        Assert.False(IsGrey(EmailBrand.Ontario));
        Assert.False(IsGrey(EmailBrand.Quebec));
        Assert.True(IsGrey("#1d2a33") && IsGrey("#5d6b75") && IsGrey("#fff") && IsGrey("#e2e8e6"));
    }

    /// <summary>A grey: its red, green and blue are within 40 of each other (the text colour #1d2a33 is 22 apart).</summary>
    private static bool IsGrey(string colour)
    {
        var hex = colour.TrimStart('#');
        if (hex.Length == 3) hex = string.Concat(hex.Select(c => $"{c}{c}"));
        var channels = Enumerable.Range(0, 3).Select(i => Convert.ToInt32(hex.Substring(i * 2, 2), 16)).ToList();
        return channels.Max() - channels.Min() <= 40;
    }

    /// <summary>QA2-002: every email that has a button or links takes the business's province for its colour.</summary>
    [Fact]
    public void The_trial_emails_use_the_province_colour()
    {
        var trial = File.ReadAllText(Path.Combine(Web(), "Reminders", "TrialEmailText.cs"));
        Assert.Contains("EmailBrand.ButtonStyle(jurisdictionCode)", trial);
        Assert.Contains("EmailBrand.Color(jurisdictionCode)", trial);
        Assert.Contains("due.JurisdictionCode", File.ReadAllText(Path.Combine(Web(), "Reminders", "TrialEmailService.cs")));
    }
}
