using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Complice.Core.Policies;

/// <summary>How a person named on a signature line signed this adopted policy.</summary>
/// <param name="OnPaper">Recorded from a signed paper sheet (never shown as an electronic signature).</param>
public sealed record SignatureLineSigner(string FullName, DateOnly SignedOn, bool OnPaper);

/// <summary>What to draw in place of one "Signature : ____ Date : ____" pair.</summary>
/// <param name="Original">The template's own characters, underscores included: the printed copy keeps them when the person has not signed.</param>
/// <param name="Signer">The person on the staff list with the line's name who signed this adopted policy, else null.</param>
public sealed record SignatureLine(string Original, SignatureLineSigner? Signer);

/// <summary>
/// Quality loop round 2 (LR2-04, owner report; Director decision 2026-12-16): some templates (the Québec harassment
/// policy after the CNESST model, Annexe 2) end with paper lines "{name}, {title}. Signature : ____ Date : ____" for
/// designated persons. Drawn as they are, they read as an empty signature and an empty date. The template text, the
/// signed text and its hash never change: only how such a pair is drawn. On screen: "signed electronically on {date}"
/// when the person named on the line (the first filled blank of the line, matched to the staff list with
/// case and accents ignored) signed this adopted policy, else "to come" in a muted style; on paper and in a PDF: the
/// date of a signature, else the real lines to sign by hand.
/// </summary>
public static partial class SignatureLines
{
    /// <summary>"Signature : ____ Date : ____" in French (any space, non-breaking or not, before ":") or English.</summary>
    [GeneratedRegex(@"Signature[   ]?:[   ]*_{3,}[   ]*Date[   ]?:[   ]*_{3,}")]
    public static partial Regex Pair();

    /// <summary>True when one of the blocks holds a signature and date pair.</summary>
    public static bool AnyIn(IEnumerable<DocumentBlock> blocks) =>
        blocks.Any(b => b.Segments.Any(s => !s.IsField && Pair().IsMatch(s.Text)));

    /// <summary>The name the line is for: its first blank, when filled.</summary>
    public static string? NameOn(DocumentBlock block) =>
        block.Segments.FirstOrDefault(s => s.IsField) is { IsMissing: false } field ? field.Text.Trim() : null;

    /// <summary>Case, accents and extra spaces ignored: "Sophie  Tremblay" is "sophie tremblay", "Hélène" is "Helene".</summary>
    public static string NameKey(string name)
    {
        var decomposed = name.Normalize(NormalizationForm.FormD);
        var plain = new StringBuilder();
        foreach (var c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) plain.Append(c);
        return string.Join(' ', plain.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant()
            .Split((char[])[' ', ' ', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>The signer for a name, from the staff who signed this adopted policy; null when none matches.</summary>
    public static SignatureLineSigner? Find(string? name, IEnumerable<SignatureLineSigner> signers) =>
        name is null ? null : signers.Where(s => NameKey(s.FullName) == NameKey(name)).OrderBy(s => s.OnPaper).FirstOrDefault();

    /// <summary>
    /// The parts of one text segment: plain text, and each signature pair as a <see cref="SignatureLine"/>.
    /// The pieces joined back with the originals give the segment's text unchanged.
    /// </summary>
    public static IEnumerable<object> Split(DocumentBlock block, TextSegment segment, IEnumerable<SignatureLineSigner> signers)
    {
        if (segment.IsField) { yield return segment.Text; yield break; }
        var position = 0;
        foreach (Match match in Pair().Matches(segment.Text))
        {
            if (match.Index > position) yield return segment.Text[position..match.Index];
            yield return new SignatureLine(match.Value, Find(NameOn(block), signers));
            position = match.Index + match.Length;
        }
        if (position < segment.Text.Length) yield return segment.Text[position..];
    }

    /// <summary>
    /// The blocks for a PDF (the binder): a pair whose person signed becomes <paramref name="signedText"/>; any other
    /// pair keeps its lines, to be signed by hand. Never for the signed text or its hash.
    /// </summary>
    public static IReadOnlyList<DocumentBlock> ForPrint(
        IReadOnlyList<DocumentBlock> blocks, IEnumerable<SignatureLineSigner> signers, Func<SignatureLineSigner, string> signedText)
    {
        var list = signers.ToList();
        if (!AnyIn(blocks)) return blocks;
        return blocks.Select(block => new DocumentBlock(block.Kind, block.Segments.SelectMany(segment =>
            Split(block, segment, list).Select(part => part switch
            {
                SignatureLine { Signer: { } signer } => new TextSegment(signedText(signer), IsField: true),
                SignatureLine line => new TextSegment(line.Original),
                string text when segment.IsField => segment with { Text = text },
                string text => new TextSegment(text),
                _ => throw new InvalidOperationException(),
            })).ToList())).ToList();
    }
}
