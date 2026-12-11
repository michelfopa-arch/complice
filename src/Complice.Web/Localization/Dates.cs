using System.Globalization;

namespace Complice.Web.Localization;

/// <summary>Dates written out without the weekday: "December 1, 2026" in English, "1er décembre 2026" in French.</summary>
public static class Dates
{
    /// <summary>In the current language.</summary>
    public static string ToLongText(this DateTime date) => date.ToLongText(CultureInfo.CurrentCulture.TwoLetterISOLanguageName);

    /// <summary>In <paramref name="culture"/> ("en" or "fr"), whatever the page's language.</summary>
    public static string ToLongText(this DateTime date, string culture)
    {
        var format = Cultures.ToCultureInfo(culture);
        return culture == "fr"
            // French writes the first of the month as "1er": "1er janvier 2026", "2 janvier 2026".
            ? (date.Day == 1 ? "1er" : date.Day.ToString(format)) + date.ToString(" MMMM yyyy", format)
            : date.ToString("MMMM d, yyyy", format);
    }

    public static string ToLongText(this DateOnly date) => date.ToDateTime(TimeOnly.MinValue).ToLongText();

    public static string ToLongText(this DateOnly date, string culture) => date.ToDateTime(TimeOnly.MinValue).ToLongText(culture);
}
