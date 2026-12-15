using System.Security.Cryptography;
using System.Text;
using Complice.Core.Policies;
using Complice.Core.Text;

namespace Complice.Core.Proof;

/// <summary>
/// The exact text of an adopted policy in one language (roadmap #93): the blocks the signing page shows, and the plain
/// text whose SHA-256 (UTF-8, no byte order mark) is the fingerprint kept with each signature
/// (tenant.Acknowledgment.DocumentHash). The signing page, the binder, the export and the signature certificate all
/// render through here, so the annex of a certificate is the text that was signed, or is not printed at all.
/// </summary>
public static class ProofText
{
    /// <param name="values">The saved answers; a field answered per language uses its answer in <paramref name="culture"/>.</param>
    /// <param name="missing">Text for an empty blank, from its field code. Defaults to "[field_code]":
    /// keep the default wherever the text is signed or hashed.</param>
    public static IReadOnlyList<DocumentBlock> Render(
        TemplateVersion version, IReadOnlyDictionary<string, string?> values, string legalName, DateTime adoptedOn, string culture,
        Func<string, string>? missing = null) =>
        Render(version, values, legalName, LongDate.Format(adoptedOn, culture), culture, missing);

    /// <summary>The plain text that is hashed: one line per block, list items start with "- ".</summary>
    public static string Build(TemplateVersion version, IReadOnlyDictionary<string, string?> values, string legalName, DateTime adoptedOn, string culture) =>
        TemplateRenderer.ToPlainText(Render(version, values, legalName, adoptedOn, culture));

    /// <summary>SHA-256 of the text as UTF-8 without a byte order mark: what any common tool gives for the .txt file.</summary>
    public static byte[] Hash(string text) => SHA256.HashData(Encoding.UTF8.GetBytes(text));

    /// <summary>The 64 lower-case hex characters of a fingerprint, as certutil and shasum print it.</summary>
    public static string Hex(byte[] hash) => Convert.ToHexString(hash).ToLowerInvariant();

    /// <summary>True when <paramref name="text"/> hashes to <paramref name="fingerprint"/>.</summary>
    public static bool Matches(string text, byte[]? fingerprint) =>
        fingerprint is { Length: 32 } && CryptographicOperations.FixedTimeEquals(Hash(text), fingerprint);

    /// <summary>The .txt file holding the text: UTF-8, no byte order mark, so its SHA-256 is the fingerprint.</summary>
    public static byte[] FileBytes(string text) => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text);

    /// <summary>"signed-text-1a2b3c4d.txt": the first 8 hex characters of the fingerprint.</summary>
    public static string FileName(byte[] hash) => $"signed-text-{Hex(hash)[..8]}.txt";

    /// <summary>
    /// SHA-256 of the text in each language with the adoption date left out. Adopting again with the same wording
    /// gives the same hashes, so employees who signed that wording in their language need not sign again.
    /// </summary>
    public static ContentHashes ContentHashes(TemplateVersion version, IReadOnlyDictionary<string, string?> values, string legalName)
    {
        return new(ContentHash("en"), ContentHash("fr"));

        // The date blank is left empty, so it renders the same placeholder every time.
        byte[] ContentHash(string culture) =>
            Hash(TemplateRenderer.ToPlainText(Render(version, values, legalName, adoptedOnText: "", culture, missing: null)));
    }

    private static IReadOnlyList<DocumentBlock> Render(
        TemplateVersion version, IReadOnlyDictionary<string, string?> values, string legalName, string adoptedOnText, string culture,
        Func<string, string>? missing)
    {
        var all = PolicyValues.ForCulture(values, culture);
        all.TryAdd(TemplateRenderer.BusinessNameField, legalName);
        all[TemplateRenderer.AdoptedOnField] = adoptedOnText;
        if (all.GetValueOrDefault(TemplateRenderer.PreparedOnField) is { } prepared
            && DateOnly.TryParseExact(prepared, "yyyy-MM-dd", out var preparedOn))
            all[TemplateRenderer.PreparedOnField] = LongDate.Format(preparedOn.ToDateTime(TimeOnly.MinValue), culture);
        return TemplateRenderer.Render(version.Body(culture), all, missing ?? (field => $"[{field}]"));
    }
}
