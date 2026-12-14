using Complice.Core.Rules;

namespace Complice.Core.Guides;

/// <summary>What a "Related" block lists (roadmap #62): free tools, rule pages and guides, all of one province's site.</summary>
public sealed record RelatedLinks(IReadOnlyList<PublicTool> Tools, IReadOnlyList<PublicObligation> Rules, IReadOnlyList<Guide> Guides)
{
    public static readonly RelatedLinks None = new([], [], []);

    public bool IsEmpty => Tools.Count == 0 && Rules.Count == 0 && Guides.Count == 0;

    /// <summary>
    /// A guide links to its tools, its rules and the other guides of its group. Nothing when the guide is not of the
    /// province: a Québec page never links to Ontario pages, and the reverse.
    /// </summary>
    public static RelatedLinks ForGuide(GuideLibrary library, string jurisdiction, IReadOnlyList<PublicObligation> rules, Guide guide) =>
        guide.Jurisdiction != jurisdiction
            ? None
            : new(guide.RelatedTools, Pick(rules, guide.Obligations),
                library.For(jurisdiction).Where(g => g.Group == guide.Group && g.Slug != guide.Slug).ToList());

    /// <summary>A tool links to the guides that name it and to the rules it checks.</summary>
    public static RelatedLinks ForTool(GuideLibrary library, string jurisdiction, IReadOnlyList<PublicObligation> rules, string toolPage) =>
        PublicTools.Find(toolPage) is { } tool && tool.IsOn(jurisdiction)
            ? new([], Pick(rules, tool.Obligations), library.ForTool(jurisdiction, toolPage))
            : None;

    /// <summary>A rule links to the guides that explain it, the tools that check it and up to 5 rules of its category.</summary>
    public static RelatedLinks ForObligation(GuideLibrary library, string jurisdiction, IReadOnlyList<PublicObligation> rules, string obligationCode) =>
        rules.FirstOrDefault(o => o.ObligationCode == obligationCode) is { } rule
            ? new(PublicTools.ForObligation(jurisdiction, obligationCode),
                rules.Where(o => o.Category == rule.Category && o.ObligationCode != obligationCode).Take(5).ToList(),
                library.ForObligation(jurisdiction, obligationCode))
            : None;

    /// <summary>The rules with these codes, in this order; codes the province does not have are left out.</summary>
    private static IReadOnlyList<PublicObligation> Pick(IReadOnlyList<PublicObligation> rules, IEnumerable<string> codes) =>
        codes.Distinct().Select(code => rules.FirstOrDefault(o => o.ObligationCode == code)).OfType<PublicObligation>().ToList();
}
