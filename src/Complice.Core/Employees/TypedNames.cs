using System.Globalization;
using System.Text;

namespace Complice.Core.Employees;

/// <summary>
/// NH-05: the name an employee types to sign, compared with the name the business has on file. Small differences are
/// fine (case, accents, hyphens, extra spaces, a nickname that starts the same, only a first or last name); only a name
/// with nothing in common gets a gentle question, and the person may still sign with it.
/// </summary>
public static class TypedNames
{
    /// <summary>True when <paramref name="typed"/> shares a word with <paramref name="onFile"/> (or one starts the
    /// other, 3 letters or more), ignoring case, accents and punctuation; true too when nothing is on file.</summary>
    public static bool Resembles(string? typed, string? onFile)
    {
        var a = Words(typed);
        var b = Words(onFile);
        if (b.Count == 0) return true;
        if (a.Count == 0) return false;
        if (string.Concat(a) == string.Concat(b)) return true;
        return a.Any(x => b.Any(y => x == y || (Math.Min(x.Length, y.Length) >= 3 && (x.StartsWith(y, StringComparison.Ordinal) || y.StartsWith(x, StringComparison.Ordinal)))));
    }

    /// <summary>Lowercase words without accents; letters and digits only.</summary>
    public static IReadOnlyList<string> Words(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return [];
        var plain = new StringBuilder(value.Length);
        foreach (var c in value.Normalize(NormalizationForm.FormD))
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(c);
            if (category == UnicodeCategory.NonSpacingMark) continue;
            plain.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
        }
        return plain.ToString().Replace("œ", "oe").Replace("æ", "ae").Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
