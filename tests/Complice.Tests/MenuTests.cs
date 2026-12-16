using System.Text.RegularExpressions;

namespace Complice.Tests;

/// <summary>
/// The signed-in menu (roadmap #97, docs/design/menu-icons-2026-12-15.md): a row from 1200 px with the account pages
/// under one menu, never icon-only, one Calendar icon. Reads the web project's files; the layout itself is checked in
/// a browser by tools/browser/paths.mjs ("Phone and desktop layout of the signed-in pages").
/// </summary>
public class MenuTests
{
    private static readonly string WebRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Complice.Web"));
    private static string Layout => File.ReadAllText(Path.Combine(WebRoot, "Pages", "Shared", "_Layout.cshtml"));

    private static string AccountMenu()
    {
        var layout = Layout;
        var start = layout.IndexOf("<li class=\"nav-item dropdown account-menu\">", StringComparison.Ordinal);
        Assert.True(start > 0, "the layout has no account menu");
        var end = layout.IndexOf("</ul>", start, StringComparison.Ordinal);
        return layout[start..end];
    }

    [Fact]
    public void The_signed_in_menu_opens_into_a_row_from_1200_px()
    {
        var layout = Layout;
        Assert.Contains("@(signedIn ? \"navbar-expand-xl\" : \"navbar-expand-md\")", layout);
        Assert.DoesNotContain("xxl", layout);
        Assert.DoesNotContain("xxl", File.ReadAllText(Path.Combine(WebRoot, "wwwroot", "css", "site.css")));
    }

    [Fact]
    public void Account_team_plan_admin_and_sign_out_are_under_the_account_menu()
    {
        var menu = AccountMenu();
        foreach (var page in new[] { "/App/Account", "/App/Team", "/App/Billing", "/Admin/Index", "/Account/SignOut" })
            Assert.Contains($"asp-page=\"{page}\"", menu);
        // The button only shows on the row; in the folded menu the links are listed with the others.
        Assert.Matches(@"<button type=""button"" class=""[^""]*dropdown-toggle d-none d-xl-flex", menu);
        Assert.Contains("@T[\"NavAccountMenu\"]", menu);
        // Nowhere else in the menu.
        var outside = Layout.Replace(menu, "");
        foreach (var page in new[] { "/App/Account", "/App/Team", "/App/Billing", "/Admin/Index", "/Account/SignOut" })
            Assert.DoesNotContain($"asp-page=\"{page}\"", outside);
    }

    [Fact]
    public void Every_menu_link_has_its_words_never_an_icon_alone()
    {
        var links = Regex.Matches(Layout, @"<(a|button) [^>]*class=""[^""]*nav-link[^""]*""[^>]*>(.*?)</\1>", RegexOptions.Singleline);
        Assert.True(links.Count >= 15, $"only {links.Count} menu links found");
        foreach (Match link in links)
            Assert.Matches(@"@T\[""[A-Za-z]+""\]", link.Groups[2].Value);
    }

    [Fact]
    public void Calendar_has_one_icon_in_the_menu_and_on_the_dashboard()
    {
        Assert.Contains("<icon name=\"calendar-event\" />@T[\"NavCalendar\"]", Layout);
        var pages = Directory.EnumerateFiles(Path.Combine(WebRoot, "Pages"), "*.cshtml", SearchOption.AllDirectories);
        Assert.DoesNotContain(pages, file => File.ReadAllText(file).Contains("calendar3", StringComparison.Ordinal));
    }

    [Fact]
    public void The_user_guide_names_the_account_menu_for_sign_out_and_the_plan()
    {
        foreach (var file in new[] { "SharedResource.resx", "SharedResource.fr.resx" })
        {
            var resx = File.ReadAllText(Path.Combine(WebRoot, "Resources", file));
            Assert.Contains("[[NavAccountMenu]], ", resx);
            Assert.DoesNotContain("[[NavSignOut]] in the menu when", resx);
            Assert.DoesNotContain("[[NavSignOut]] dans le menu quand", resx);
        }
    }
}
