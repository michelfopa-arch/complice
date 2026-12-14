namespace Complice.Core.Guides;

/// <summary>
/// A free public tool (calculator or checker) for the links between guides, tools and rules (roadmap #62).
/// Jurisdiction: the only province's site that has it, or null when every site has it (the rules quiz).
/// TitleKey and IntroKey name the page's title and introduction in the web resources. Obligations: the rule codes
/// the tool checks, for links from the tool to the rule pages and back.
/// </summary>
public sealed record PublicTool(string Page, string? Jurisdiction, string TitleKey, string IntroKey, IReadOnlyList<string> Obligations)
{
    public bool IsOn(string jurisdiction) => Jurisdiction is null || Jurisdiction == jurisdiction;
}

/// <summary>The free public tools, in the order of the tools page.</summary>
public static class PublicTools
{
    public const string Quiz = "/Tools/WhichRules";

    public static readonly IReadOnlyList<PublicTool> All =
    [
        new(Quiz, null, "QuizTitle", "QuizIntro", []),
        new("/Tools/JobPostingChecker", "ON", "JobCheckTitle", "JobCheckIntro", ["job_postings", "ai_disclosure"]),
        new("/Tools/TerminationPay", "ON", "TermTitle", "TermIntro", []),
        new("/Tools/VacationPay", "ON", "VacTitle", "VacIntro", []),
        new("/Tools/HolidayPay", "ON", "HolTitle", "HolIntro", []),
        new("/Tools/QuebecTerminationNotice", "QC", "QcNoticeTitle", "QcNoticeIntro", []),
        new("/Tools/QuebecVacationPay", "QC", "QcVacTitle", "QcVacIntro", []),
        new("/Tools/QuebecHolidayPay", "QC", "QcHolTitle", "QcHolIntro", []),
    ];

    public static PublicTool? Find(string page) => All.FirstOrDefault(t => t.Page == page);

    /// <summary>The tools of a province's site.</summary>
    public static IReadOnlyList<PublicTool> For(string jurisdiction) => All.Where(t => t.IsOn(jurisdiction)).ToList();

    /// <summary>The tools of a province's site that check this rule.</summary>
    public static IReadOnlyList<PublicTool> ForObligation(string jurisdiction, string obligationCode) =>
        All.Where(t => t.IsOn(jurisdiction) && t.Obligations.Contains(obligationCode)).ToList();
}
