using System.Globalization;
using System.Text;

namespace Complice.Core.Proof;

/// <summary>
/// The name a certificate or a receipt PDF is saved under (roadmap #93), in the reader's language with the policy's
/// title rather than its template code (NH-15): "receipt-lea-tremblay-20261221.pdf" / "recu-lea-tremblay-20261221.pdf",
/// "signature-lea-tremblay-workplace-harassment-policy-20261221.pdf" / "certificat-lea-tremblay-politique-sur-le-harcelement-…".
/// </summary>
public static class ProofFileName
{
    public static string Pdf(IReadOnlyList<ProofSignature> signatures, ProofMode mode, string culture)
    {
        var first = signatures[0].Record;
        var french = culture == "fr";
        var kind = mode == ProofMode.Receipt ? (french ? "recu" : "receipt") : (french ? "certificat" : "signature");
        return $"{kind}-{Slug(first.EmployeeName)}-"
            + (signatures.Count == 1 ? $"{Slug(first.Title(culture) is { Length: > 0 } title ? title : first.TemplateCode)}-" : "")
            + $"{signatures[^1].Record.SignedUtc:yyyyMMdd}.pdf";
    }

    /// <summary>"Marc-André Gagné" → "marc-andre-gagne", for file names.</summary>
    public static string Slug(string value)
    {
        var plain = new StringBuilder();
        foreach (var c in value.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            plain.Append(char.IsAsciiLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-');
        }
        var slug = string.Join('-', plain.ToString().Split('-', StringSplitOptions.RemoveEmptyEntries));
        return slug.Length == 0 ? "x" : slug[..Math.Min(slug.Length, 40)].TrimEnd('-');
    }
}
