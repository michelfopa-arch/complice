using System.Globalization;

namespace Complice.Core.Text;

/// <summary>
/// Dates written out without the weekday, "December 1, 2026" in English and "1er décembre 2026" in French, and the
/// time as the business sees it (Eastern time, like rules.fn_Today). The web pages' date helpers use these, so the
/// screens, the binder and the signature certificate write a date the same way.
/// </summary>
public static class LongDate
{
    private static readonly TimeZoneInfo Eastern = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");

    /// <summary>"en" → en-CA and "fr" → fr-CA.</summary>
    public static CultureInfo CultureOf(string language) => new(language == "fr" ? "fr-CA" : "en-CA");

    /// <summary>In <paramref name="culture"/> ("en" or "fr").</summary>
    public static string Format(DateTime date, string culture)
    {
        var format = CultureOf(culture);
        return culture == "fr"
            // French writes the first of the month as "1er": "1er janvier 2026", "2 janvier 2026".
            ? (date.Day == 1 ? "1er" : date.Day.ToString(format)) + date.ToString(" MMMM yyyy", format)
            : date.ToString("MMMM d, yyyy", format);
    }

    /// <summary>A UTC time in Toronto (Ontario and Québec are both on Eastern time).</summary>
    public static DateTime EasternTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Eastern);
}
