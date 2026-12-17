using System.Globalization;
using Complice.Core.Text;

namespace Complice.Web.Localization;

/// <summary>Dates written out without the weekday: "December 1, 2026" in English, "1er décembre 2026" in French.</summary>
public static class Dates
{
    /// <summary>In the current language.</summary>
    public static string ToLongText(this DateTime date) => date.ToLongText(CultureInfo.CurrentCulture.TwoLetterISOLanguageName);

    /// <summary>In <paramref name="culture"/> ("en" or "fr"), whatever the page's language (one rule: <see cref="LongDate"/>).</summary>
    public static string ToLongText(this DateTime date, string culture) => LongDate.Format(date, culture);

    public static string ToLongText(this DateOnly date) => date.ToDateTime(TimeOnly.MinValue).ToLongText();

    public static string ToLongText(this DateOnly date, string culture) => date.ToDateTime(TimeOnly.MinValue).ToLongText(culture);

    /// <summary>A clock time in the current language: "15:55" in English, "15 h 55" in French (QA pre-pilot PP-07: one
    /// Québec form on every page, as the proof documents write it).</summary>
    public static string ToTimeText(this DateTime time) =>
        CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "fr" ? $"{time.Hour}\u00A0h\u00A0{time:mm}" : time.ToString("HH:mm", CultureInfo.InvariantCulture);
}
