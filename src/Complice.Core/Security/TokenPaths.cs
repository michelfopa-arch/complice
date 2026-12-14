using System.Text.RegularExpressions;

namespace Complice.Core.Security;

/// <summary>
/// The addresses whose path carries a link token: an employee's signing link, the email preferences link, the calendar
/// feed, the newsletter confirm and unsubscribe links, and the closing email's download link. <see cref="Mask"/> replaces the token with "{token}" wherever
/// such a path is kept (telemetry, the error log, the error email), so a stored address never opens anything.
/// The same rules are in src/Complice.Database/Seed/MaskTokenPaths.sql for rows saved before.
/// </summary>
public static partial class TokenPaths
{
    public const string Placeholder = "{token}";

    // "/{lang}/sign/…", "/{lang}/email-preferences/…", "/{lang}/news/confirm/…", "/{lang}/news/unsubscribe/…" and
    // "/{lang}/closed-download/…" (the language is optional, so a path without it is masked too), and "/calendar/….ics".
    // MaskTokenPaths.sql does not list closed-download: no saved row predates that address. The token ends at the next
    // "/", "?", "#", space or quote; in the calendar address also at the "." of ".ics".
    [GeneratedRegex(@"(?<prefix>/(?:[a-z]{2}/)?(?:sign|email-preferences|news/confirm|news/unsubscribe|closed-download)/)(?!\{token\}(?:[/?#\s""'<>]|$))[^/?#\s""'<>]+",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PageToken();

    [GeneratedRegex(@"(?<prefix>/calendar/)(?!\{token\}(?:[./?#\s""'<>]|$))[^./?#\s""'<>]+",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CalendarToken();

    /// <summary>The text with every token of these addresses replaced by "{token}"; null stays null. Safe to apply twice.</summary>
    [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(text))]
    public static string? Mask(string? text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        var masked = PageToken().Replace(text, "${prefix}" + Placeholder);
        return CalendarToken().Replace(masked, "${prefix}" + Placeholder);
    }

    /// <summary>The tags of a request's telemetry that hold its address (OpenTelemetry semantic conventions, old and new).</summary>
    public static readonly IReadOnlyList<string> AddressTags = ["url.path", "url.full", "http.target", "http.url", "http.route"];

    /// <summary>Masks the address tags and the name of one request's telemetry before it is exported (Application Insights).</summary>
    public static void Mask(System.Diagnostics.Activity activity)
    {
        foreach (var tag in AddressTags)
            if (activity.GetTagItem(tag) is string value && Mask(value) is var masked && masked != value)
                activity.SetTag(tag, masked);
        if (Mask(activity.DisplayName) is var name && name != activity.DisplayName) activity.DisplayName = name;
    }
}
