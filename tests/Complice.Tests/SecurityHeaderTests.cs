using System.Text.RegularExpressions;
using Complice.Core.Security;

namespace Complice.Tests;

/// <summary>The security headers and what they rely on in the pages (roadmap #21, AD-27). No database.</summary>
public class SecurityHeaderTests
{
    private static readonly string WebRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Complice.Web"));

    [Fact]
    public void The_policy_allows_only_this_site_and_the_Stripe_pages()
    {
        var csp = SecurityHeaders.ContentSecurityPolicy();
        Assert.Contains("script-src 'self'", csp);
        Assert.Contains("style-src 'self'", csp);
        Assert.Contains("frame-ancestors 'none'", csp);
        Assert.Contains("object-src 'none'", csp);
        Assert.Contains("form-action 'self' https://checkout.stripe.com https://billing.stripe.com https://accounts.google.com https://login.microsoftonline.com https://login.live.com", csp);
        Assert.DoesNotContain("unsafe", csp);
        Assert.DoesNotContain("ws:", csp);
        Assert.Contains("connect-src 'self' ws: wss:", SecurityHeaders.ContentSecurityPolicy(development: true));

        var headers = SecurityHeaders.ForEveryResponse();
        Assert.Equal("nosniff", headers["X-Content-Type-Options"]);
        Assert.Equal("DENY", headers["X-Frame-Options"]);
        Assert.Equal("same-origin", headers["Referrer-Policy"]);
    }

    [Fact]
    public void A_private_site_asks_search_engines_not_to_list_any_page()
    {
        Assert.False(SecurityHeaders.ForEveryResponse().ContainsKey("X-Robots-Tag"));
        var headers = SecurityHeaders.ForEveryResponse(noIndex: true);
        Assert.Equal("noindex, nofollow", headers["X-Robots-Tag"]);
        Assert.Equal("DENY", headers["X-Frame-Options"]);
    }

    [Theory]
    [InlineData("/en/sign/abc", false, false, true)]
    [InlineData("/fr/email-preferences/abc", false, false, true)]
    [InlineData("/en/news/confirm/abc", false, false, true)]
    [InlineData("/en/news/unsubscribe/abc", false, false, true)]
    [InlineData("/en/account/verify", false, false, true)]
    [InlineData("/calendar/abc.ics", false, false, true)]
    [InlineData("/fr/app/employees", true, false, true)]
    [InlineData("/en/tools/vacation-pay", true, false, true)]      // a signed-in person's page, whatever it is
    [InlineData("/css/site.css", true, true, false)]              // static files keep their own caching
    [InlineData("/en/news", false, false, false)]
    [InlineData("/en/news/2026-12-ontario", false, false, false)]
    [InlineData("/en/tools/vacation-pay", false, false, false)]
    [InlineData("/", false, false, false)]
    public void Private_pages_are_never_kept_by_the_browser(string path, bool signedIn, bool responseSetsCaching, bool noStore) =>
        Assert.Equal(noStore, SecurityHeaders.NoStore(path, signedIn, responseSetsCaching));

    [Fact]
    public void Pages_have_no_inline_script_or_style_the_policy_would_block()
    {
        var problems = new List<string>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(WebRoot, "Pages"), "*.cshtml", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            var name = Path.GetRelativePath(WebRoot, file);
            if (Regex.IsMatch(text, @"\sstyle=""")) problems.Add($"{name}: style=\"...\" (use a class in wwwroot/css/site.css)");
            if (Regex.IsMatch(text, @"\son[a-z]+=""")) problems.Add($"{name}: inline event handler (use wwwroot/js/page.js)");
            if (Regex.IsMatch(text, @"<style[\s>]")) problems.Add($"{name}: <style> block");
            // Only scripts with a src, or data blocks such as JSON-LD, which browsers do not run.
            foreach (Match script in Regex.Matches(text, @"<script(?![^>]*\ssrc=)(?![^>]*type=""application/ld\+json"")[^>]*>"))
                problems.Add($"{name}: inline {script.Value}");
        }
        Assert.Empty(problems);
    }
}
