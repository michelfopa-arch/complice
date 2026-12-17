using System.Text;
using System.Text.RegularExpressions;

namespace Complice.Core.Policies;

public enum BlockKind { Heading, Paragraph, ListItem }

/// <summary>A piece of text: either template text, or a filled blank (IsField), or an empty blank (IsMissing).</summary>
public sealed record TextSegment(string Text, bool IsField = false, bool IsMissing = false);

public sealed record DocumentBlock(BlockKind Kind, IReadOnlyList<TextSegment> Segments)
{
    public string PlainText => string.Concat(Segments.Select(s => s.Text));
}

/// <summary>
/// Turns a template body into blocks the web page and the PDF can draw (format in rules.TemplateVersion):
/// "## " heading, "- " list item, other lines paragraphs, {{field_code}} blanks, "?? " a line kept only when one of
/// its blanks is filled.
/// Values are kept as plain text: whoever draws the blocks encodes them, so a value can never inject markup.
/// </summary>
public static partial class TemplateRenderer
{
    public const string BusinessNameField = "business_name";
    public const string AdoptedOnField = "adopted_on";
    /// <summary>The date the business first adopted the template, kept in the answers as yyyy-MM-dd.
    /// Some laws ask a policy to show when it was prepared as well as when it last changed.</summary>
    public const string PreparedOnField = "prepared_on";
    /// <summary>Starts a template line shown only when one of its blanks has an answer (an optional person).</summary>
    public const string OptionalLinePrefix = "?? ";

    [GeneratedRegex(@"\{\{([a-z0-9_]+)\}\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"^\{\{([a-z0-9_]+)\}\}$")]
    private static partial Regex SoleBlank();

    /// <param name="missing">Text shown for an empty blank, from its field code (for example the field's label).</param>
    public static IReadOnlyList<DocumentBlock> Render(
        string body, IReadOnlyDictionary<string, string?> values, Func<string, string> missing)
    {
        var blocks = new List<DocumentBlock>();
        foreach (var raw in body.Split('\n'))
        {
            var line = raw.TrimEnd('\r').Trim();
            if (line.Length == 0) continue;

            // A line for an optional blank (QA pre-pilot 2026-12-17, the second designated person of a one-person
            // business): "?? " keeps it only when one of its blanks has an answer, so the text never names nobody.
            // A line with no blank (a business's own text) is left as written.
            if (line.StartsWith(OptionalLinePrefix, StringComparison.Ordinal) && Placeholder().Matches(line) is { Count: > 0 } blanks)
            {
                if (!blanks.Any(m => values.GetValueOrDefault(m.Groups[1].Value)?.Trim() is { Length: > 0 })) continue;
                line = line[OptionalLinePrefix.Length..].Trim();
            }

            // A blank alone on its line gives one block a line of its answer (a list of risks, of measures): "- " starts
            // a list item, anything else is a paragraph. An answer never makes a heading. QA pre-pilot m-01: an answer of
            // one line that starts with "- " is a list item too, as the form's hint and its examples suggest.
            if (SoleBlank().Match(line) is { Success: true } sole
                && values.GetValueOrDefault(sole.Groups[1].Value)?.Trim() is { Length: > 0 } answer)
            {
                foreach (var part in answer.Split('\n').Select(p => p.TrimEnd('\r').Trim()).Where(p => p.Length > 0))
                {
                    blocks.Add(part.StartsWith("- ", StringComparison.Ordinal)
                        ? new DocumentBlock(BlockKind.ListItem, [new TextSegment(part[2..].Trim(), IsField: true)])
                        : new DocumentBlock(BlockKind.Paragraph, [new TextSegment(part, IsField: true)]));
                }
                continue;
            }

            var (kind, text) = line switch
            {
                _ when line.StartsWith("## ", StringComparison.Ordinal) => (BlockKind.Heading, line[3..]),
                _ when line.StartsWith("- ", StringComparison.Ordinal) => (BlockKind.ListItem, line[2..]),
                _ => (BlockKind.Paragraph, line),
            };
            blocks.Add(new DocumentBlock(kind, Segments(text, values, missing)));
        }
        return blocks;
    }

    /// <summary>The fields a body uses, in order of first use.</summary>
    public static IReadOnlyList<string> FieldsUsed(string body) =>
        Placeholder().Matches(body).Select(m => m.Groups[1].Value).Distinct().ToList();

    /// <summary>The document as plain text, one block per line (for hashing and plain-text email).</summary>
    public static string ToPlainText(IEnumerable<DocumentBlock> blocks)
    {
        var text = new StringBuilder();
        foreach (var block in blocks)
        {
            text.Append(block.Kind == BlockKind.ListItem ? "- " : "").Append(block.PlainText).Append('\n');
        }
        return text.ToString();
    }

    private static List<TextSegment> Segments(string text, IReadOnlyDictionary<string, string?> values, Func<string, string> missing)
    {
        var segments = new List<TextSegment>();
        var position = 0;
        foreach (Match match in Placeholder().Matches(text))
        {
            if (match.Index > position) segments.Add(new TextSegment(text[position..match.Index]));

            var field = match.Groups[1].Value;
            var value = values.GetValueOrDefault(field)?.Trim();
            // QA pre-pilot M-02 (QA-011 for the policy texts): an answer that ends with "." (a business named "Maple
            // Hardware Ltd.", a title "Dir. gén.") put where the text has "{{field}}." loses its own period: one, not two.
            var end = match.Index + match.Length;
            if (value is { Length: > 1 } && value.EndsWith('.') && end < text.Length && text[end] == '.')
                value = value[..^1];
            segments.Add(string.IsNullOrEmpty(value)
                ? new TextSegment(missing(field), IsField: true, IsMissing: true)
                : new TextSegment(value, IsField: true));
            position = match.Index + match.Length;
        }
        if (position < text.Length) segments.Add(new TextSegment(text[position..]));
        return segments;
    }
}
