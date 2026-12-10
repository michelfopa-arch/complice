using System.Globalization;

namespace Complice.Web.Localization;

/// <summary>Dates written out in the current language, without the weekday:
/// "December 1, 2026" in English, "1 décembre 2026" in French.</summary>
public static class Dates
{
    public static string ToLongText(this DateTime date) =>
        CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "fr"
            // French writes the first of the month as "1er": "1er janvier 2026", "2 janvier 2026".
            ? (date.Day == 1 ? "1er" : date.Day.ToString(CultureInfo.CurrentCulture)) + date.ToString(" MMMM yyyy", CultureInfo.CurrentCulture)
            : date.ToString("MMMM d, yyyy", CultureInfo.CurrentCulture);

    public static string ToLongText(this DateOnly date) => date.ToDateTime(TimeOnly.MinValue).ToLongText();
}
