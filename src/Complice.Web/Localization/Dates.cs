using System.Globalization;

namespace Complice.Web.Localization;

/// <summary>Dates written out in the current language, without the weekday:
/// "December 1, 2026" in English, "1 décembre 2026" in French.</summary>
public static class Dates
{
    public static string ToLongText(this DateTime date) =>
        date.ToString(CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "fr" ? "d MMMM yyyy" : "MMMM d, yyyy", CultureInfo.CurrentCulture);

    public static string ToLongText(this DateOnly date) => date.ToDateTime(TimeOnly.MinValue).ToLongText();
}
