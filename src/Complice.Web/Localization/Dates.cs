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
}
