namespace Complice.Core.Security;

/// <summary>
/// The security headers on every response (roadmap #21, AD-27). Kept here, not in the web project, so tests can check them.
/// </summary>
public static class SecurityHeaders
{
    /// <summary>
    /// Content security policy: scripts, styles, fonts and images come from this site only, with no inline script or style
    /// (pages use classes and wwwroot/js/page.js). Forms may lead to Stripe (the billing buttons post here and are
    /// then sent on to Stripe Checkout or the customer portal) and to Google or Microsoft (sign-in buttons). No site may show these pages in a frame.
    /// </summary>
    /// <param name="development">Adds the websocket that "dotnet watch" uses to refresh the browser.</param>
    public static string ContentSecurityPolicy(bool development = false) => string.Join("; ",
        "default-src 'self'",
        "script-src 'self'",
        "style-src 'self'",
        "img-src 'self' data:",
        "font-src 'self'",
        development ? "connect-src 'self' ws: wss:" : "connect-src 'self'",
        // Guide videos (roadmap #64) and a business's own training videos (roadmap #39): the youtube-nocookie.com or Vimeo
        // player (dnt=1), added to the page only after a click.
        "frame-src https://www.youtube-nocookie.com https://player.vimeo.com",
        "object-src 'none'",
        "base-uri 'self'",
        "frame-ancestors 'none'",
        // The sign-in buttons post here and are sent on to Google or Microsoft (docs/design/sign-in-providers.md).
        "form-action 'self' https://checkout.stripe.com https://billing.stripe.com https://accounts.google.com https://login.microsoftonline.com https://login.live.com",
        "upgrade-insecure-requests");

    /// <summary>The headers every response carries, with their values.</summary>
    /// <param name="noIndex">Setting Seo:NoIndex: the site is private (on Azure before launch), so search engines must not
    /// list any page. scripts/azure-provision.ps1 sets it until it runs with -Public.</param>
    public static IReadOnlyDictionary<string, string> ForEveryResponse(bool development = false, bool noIndex = false)
    {
        var headers = Base(development);
        if (noIndex) headers["X-Robots-Tag"] = "noindex, nofollow";
        return headers;
    }

    private static Dictionary<string, string> Base(bool development) => new()
    {
        ["Content-Security-Policy"] = ContentSecurityPolicy(development),
        ["X-Content-Type-Options"] = "nosniff",
        ["X-Frame-Options"] = "DENY",
        // Signing, email-preference and calendar addresses hold a secret: never send any part of them to another site.
        ["Referrer-Policy"] = "same-origin",
        ["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=(), usb=(), browsing-topics=()",
        ["Cross-Origin-Opener-Policy"] = "same-origin",
    };

    /// <summary>
    /// True when the browser and any proxy must not keep a copy of the response: pages for a signed-in person, and pages
    /// reached through a secret link (signing, email preferences, newsletter confirmation and unsubscribe, account
    /// links), so the next person on a shared computer cannot bring them back with the Back button.
    /// </summary>
    /// <param name="responseSetsCaching">The response chose its own caching (static files do): kept for signed-in people.</param>
    public static bool NoStore(string path, bool signedIn, bool responseSetsCaching = false)
    {
        if (signedIn && !responseSetsCaching) return true;
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        // Paths start with the language: /en/sign/{token}, /fr/email-preferences/{token}, /en/news/confirm/{token} ...
        var rest = parts.Length > 1 && parts[0].Length == 2 ? parts[1..] : parts;
        if (rest.Length == 0) return false;
        return rest[0].ToLowerInvariant() switch
        {
            "sign" or "email-preferences" or "account" or "app" or "admin" => true,
            "news" => rest.Length > 1 && rest[1].ToLowerInvariant() is "confirm" or "unsubscribe",
            "calendar" => true,
            _ => false,
        };
    }
}
