namespace Complice.Core.Policies;

public enum ChangeKind { Same, Added, Removed }

/// <summary>One block of the policy text, and whether the new version keeps, adds or removes it.</summary>
public sealed record BlockChange(ChangeKind Kind, DocumentBlock Block);

/// <summary>Changed blocks under the heading they belong to (null before the first heading).</summary>
public sealed record ChangeGroup(DocumentBlock? Heading, IReadOnlyList<BlockChange> Changes);

/// <summary>What adopting a newer version of a template takes: the answers carried over and the blanks still to fill.</summary>
/// <param name="Values">The answers for the new version's fields: the earlier ones (in each language for a field to translate),
/// else the field's default under its code, else empty.</param>
/// <param name="NewFields">Fields the earlier version did not have.</param>
/// <param name="MissingFields">Required fields still empty after carrying the answers over: the business must fill them.</param>
public sealed record PolicyUpdatePlan(
    IReadOnlyDictionary<string, string?> Values, IReadOnlyList<TemplateField> NewFields, IReadOnlyList<TemplateField> MissingFields);

/// <summary>Moving a business from the template version it adopted to a newer one, after a law change.</summary>
public static class PolicyUpdate
{
    public static PolicyUpdatePlan Plan(TemplateVersion from, TemplateVersion to, IReadOnlyDictionary<string, string?> previous)
    {
        var known = from.Fields.Select(f => f.FieldCode).ToHashSet(StringComparer.Ordinal);
        var values = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var field in to.Fields)
        {
            // Every answer the field had: for both languages, or one per language.
            var carried = false;
            foreach (var key in PolicyValues.Keys(field.FieldCode))
            {
                if (string.IsNullOrWhiteSpace(previous.GetValueOrDefault(key))) continue;
                values[key] = previous[key];
                carried = true;
            }
            if (!carried) values[field.FieldCode] = field.DefaultValue;
        }
        return new PolicyUpdatePlan(
            values,
            to.Fields.Where(f => !known.Contains(f.FieldCode)).ToList(),
            to.Fields.Where(f => f.IsRequired && !PolicyValues.HasAnswer(values, f.FieldCode)).ToList());
    }

    /// <summary>
    /// Compares two renderings of a policy block by block (longest common subsequence), so a business sees
    /// what the new version changes in its own text. A changed block shows as removed, then added.
    /// </summary>
    public static IReadOnlyList<BlockChange> Compare(IReadOnlyList<DocumentBlock> before, IReadOnlyList<DocumentBlock> after)
    {
        static string Key(DocumentBlock block) => $"{(int)block.Kind}|{block.PlainText.Trim()}";
        var a = before.Select(Key).ToArray();
        var b = after.Select(Key).ToArray();

        // common[i, j]: length of the longest common subsequence of a[i..] and b[j..].
        var common = new int[a.Length + 1, b.Length + 1];
        for (var i = a.Length - 1; i >= 0; i--)
            for (var j = b.Length - 1; j >= 0; j--)
                common[i, j] = a[i] == b[j] ? common[i + 1, j + 1] + 1 : Math.Max(common[i + 1, j], common[i, j + 1]);

        var changes = new List<BlockChange>();
        int x = 0, y = 0;
        while (x < a.Length || y < b.Length)
        {
            if (x < a.Length && y < b.Length && a[x] == b[y])
            {
                changes.Add(new BlockChange(ChangeKind.Same, after[y]));
                x++; y++;
            }
            else if (x < a.Length && (y == b.Length || common[x + 1, y] >= common[x, y + 1]))
            {
                changes.Add(new BlockChange(ChangeKind.Removed, before[x++]));
            }
            else
            {
                changes.Add(new BlockChange(ChangeKind.Added, after[y++]));
            }
        }
        return changes;
    }

    /// <summary>
    /// Only the changes, each under the heading of its section in the new text (or the old one, for a removed heading),
    /// so a long policy reads as a short list. Empty when the wording is the same.
    /// </summary>
    public static IReadOnlyList<ChangeGroup> Group(IReadOnlyList<BlockChange> changes)
    {
        var groups = new List<ChangeGroup>();
        DocumentBlock? heading = null;
        List<BlockChange>? current = null;
        foreach (var change in changes)
        {
            if (change.Kind == ChangeKind.Same)
            {
                if (change.Block.Kind == BlockKind.Heading) { heading = change.Block; current = null; }
                continue;
            }
            if (change.Block.Kind == BlockKind.Heading)
            {
                // A heading added or removed is a section of its own: no earlier heading above it.
                current = [];
                groups.Add(new ChangeGroup(null, current));
            }
            else if (current is null)
            {
                current = [];
                groups.Add(new ChangeGroup(heading, current));
            }
            current.Add(change);
        }
        return groups;
    }
}
