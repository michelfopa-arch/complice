using System.Globalization;

namespace Complice.Core.Text;

/// <summary>
/// Fills an interface text's {0} {1} blanks, like string.Format, with two additions every text gets (QA-011, QA-014):
/// <list type="bullet">
/// <item>Plurals: "{0} {0:plural:day|days} left" writes "1 day left" and "3 days left". French uses the singular below
/// 2 ("0 jour", "1,5 semaine"), English only for exactly 1. The count can be a number or a number written as text.</item>
/// <item>No double period: a value that ends with "." (a business named "Côté &amp; Fils inc.") put where the text has
/// "{0}." loses its own period there, so the sentence ends with one; a use of "{0}" not followed by a period keeps it.</item>
/// </list>
/// </summary>
public static class TextFormat
{
    private const string Plural = "plural:";

    public static string Format(string format, object?[] arguments, CultureInfo culture, CultureInfo language)
    {
        var values = new List<object?>(arguments);
        for (var i = 0; i < arguments.Length; i++)
        {
            // QA pre-pilot M-02: each use is looked at on its own. "Contact {0}. Complice sends this email for {0};"
            // gives "Contact Café Belle-Rive inc. Complice sends this email for Café Belle-Rive inc.;": the use followed
            // by a period takes the name without its own, the other use keeps it.
            if (arguments[i] is not string { Length: > 1 } text || !text.EndsWith('.')) continue;
            var blank = "{" + i.ToString(CultureInfo.InvariantCulture) + "}.";
            if (!format.Contains(blank, StringComparison.Ordinal)) continue;
            format = format.Replace(blank, "{" + values.Count.ToString(CultureInfo.InvariantCulture) + "}.", StringComparison.Ordinal);
            values.Add(text[..^1]);
        }
        return string.Format(new Formatter(culture, language), format, values.ToArray());
    }

    /// <summary>True when <paramref name="count"/> takes the singular in <paramref name="language"/>.</summary>
    public static bool IsSingular(decimal count, CultureInfo language) =>
        language.TwoLetterISOLanguageName == "fr" ? Math.Abs(count) < 2 : count == 1;

    private static decimal? Count(object? value, CultureInfo culture) => value switch
    {
        null => null,
        string s when decimal.TryParse(s, NumberStyles.Number, culture, out var parsed) => parsed,
        string s when decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) => parsed,
        string => null,
        IConvertible convertible => convertible.ToDecimal(CultureInfo.InvariantCulture),
        _ => null,
    };

    private sealed class Formatter(CultureInfo culture, CultureInfo language) : IFormatProvider, ICustomFormatter
    {
        public object? GetFormat(Type? formatType) =>
            formatType == typeof(ICustomFormatter) ? this : culture.GetFormat(formatType);

        public string Format(string? format, object? arg, IFormatProvider? formatProvider)
        {
            if (format is not null && format.StartsWith(Plural, StringComparison.Ordinal))
            {
                var forms = format[Plural.Length..].Split('|');
                var singular = Count(arg, culture) is { } count && IsSingular(count, language);
                return singular || forms.Length < 2 ? forms[0] : forms[1];
            }
            return arg switch
            {
                null => "",
                IFormattable formattable => formattable.ToString(format, culture),
                _ => arg.ToString() ?? "",
            };
        }
    }
}
