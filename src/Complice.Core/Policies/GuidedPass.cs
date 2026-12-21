using System.Text.RegularExpressions;

namespace Complice.Core.Policies;

/// <summary>
/// Roadmap #87, slice H: "Review and adopt, one after another". The templates marked required from the business's
/// answers, not adopted and not covered by an own policy, opened one at a time in the order of the policies page. The
/// pass keeps no state of its own: the queue is computed from the list each time, and what the owner did in this pass
/// travels in the address ("skip" and "done", template codes separated by commas).
/// Standing rule (roadmap #94, Ontario Law Society Act s. 1(6)): the pass only opens forms. The owner reads each one and
/// clicks Adopt themself, or skips it; nothing is adopted or selected for them, and there is no "adopt all".
/// </summary>
public sealed partial record GuidedPass(
    IReadOnlyList<PolicySummary> Adopted, IReadOnlyList<PolicySummary> Skipped, IReadOnlyList<PolicySummary> Remaining)
{
    /// <summary>More codes than any province has templates are ignored (the address stays short).</summary>
    public const int MaxCodes = 40;

    /// <summary>The templates the pass opens, in the policies page's order: required, not adopted, not covered by an
    /// own policy, and adoptable now on the business's plan. Own policies are never part of it.</summary>
    public static IReadOnlyList<PolicySummary> Queue(IEnumerable<PolicySummary> policies) =>
        PolicyList.Ordered(policies).Where(p => !p.IsOwn && p.IsRequiredToAdopt && p.CanAdopt).ToList();

    /// <summary>
    /// The pass as it stands. <paramref name="done"/>: the codes adopted in this pass (only those adopted now are listed,
    /// so a code typed in the address proves nothing); <paramref name="skipped"/>: the codes the owner skipped, still not
    /// adopted; the rest of the queue is what remains, in order.
    /// </summary>
    public static GuidedPass Of(IEnumerable<PolicySummary> policies, IEnumerable<string> skipped, IEnumerable<string> done)
    {
        var list = policies.Where(p => !p.IsOwn).ToList();
        var byCode = list.ToDictionary(p => p.TemplateCode, StringComparer.Ordinal);
        var doneCodes = done.Distinct(StringComparer.Ordinal).ToList();
        var skippedCodes = skipped.Distinct(StringComparer.Ordinal).Where(c => !doneCodes.Contains(c, StringComparer.Ordinal)).ToList();
        var adopted = doneCodes.Select(c => byCode.GetValueOrDefault(c)).OfType<PolicySummary>().Where(p => p.AdoptedPolicyId is not null).ToList();
        var skippedList = skippedCodes.Select(c => byCode.GetValueOrDefault(c)).OfType<PolicySummary>().Where(p => p.AdoptedPolicyId is null).ToList();
        var seen = new HashSet<string>(doneCodes.Concat(skippedCodes), StringComparer.Ordinal);
        return new GuidedPass(adopted, skippedList, Queue(list).Where(p => !seen.Contains(p.TemplateCode)).ToList());
    }

    /// <summary>The next template to open, if any.</summary>
    public PolicySummary? Next => Remaining.Count > 0 ? Remaining[0] : null;

    /// <summary>Every template of this pass: adopted, skipped and still to come.</summary>
    public int Total => Adopted.Count + Skipped.Count + Remaining.Count;

    /// <summary>The place of <see cref="Next"/> in the pass, from 1 ("Policy 2 of 5").</summary>
    public int Position => Adopted.Count + Skipped.Count + 1;

    public bool IsNext(string code) => string.Equals(Next?.TemplateCode, code, StringComparison.Ordinal);

    /// <summary>The "skip" value of the address, null when nothing was skipped.</summary>
    public string? SkipValue => Join(Skipped.Select(p => p.TemplateCode));

    /// <summary>The "done" value of the address, null when nothing was adopted in this pass.</summary>
    public string? DoneValue => Join(Adopted.Select(p => p.TemplateCode));

    /// <summary>The address values once the owner skips <paramref name="code"/>.</summary>
    public (string? Skip, string? Done) AfterSkip(string code) =>
        (Join(Skipped.Select(p => p.TemplateCode).Append(code)), DoneValue);

    /// <summary>The address values once the owner adopted <paramref name="code"/> themself.</summary>
    public (string? Skip, string? Done) AfterAdopt(string code) =>
        (Join(Skipped.Select(p => p.TemplateCode).Where(c => c != code)), Join(Adopted.Select(p => p.TemplateCode).Append(code)));

    /// <summary>Template codes from the address: lower case letters, digits and "_" only, no repeats, at most <see cref="MaxCodes"/>.</summary>
    public static IReadOnlyList<string> Parse(string? value) => string.IsNullOrWhiteSpace(value) ? [] :
        value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
             .Where(c => c.Length <= 64 && CodePattern().IsMatch(c))
             .Distinct(StringComparer.Ordinal)
             .Take(MaxCodes)
             .ToList();

    /// <summary>Codes joined for the address, null when there are none.</summary>
    public static string? Join(IEnumerable<string> codes)
    {
        var list = codes.Distinct(StringComparer.Ordinal).ToList();
        return list.Count == 0 ? null : string.Join(",", list);
    }

    [GeneratedRegex("^[a-z0-9_]+$")]
    private static partial Regex CodePattern();
}
