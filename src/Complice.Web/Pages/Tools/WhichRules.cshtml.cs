using Complice.Web.Monitoring;
using Complice.Core.Guides;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.Tools;

/// <summary>
/// Free public quiz: the business setup questions, answered without an account, then the rules that apply.
/// A GET form, so a result can be bookmarked or shared; nothing is stored. "Start my trial" carries the answers
/// through sign-in to the business setup page, which arrives filled in.
/// </summary>
[EnableRateLimiting("tools")]
public class WhichRulesModel(
    BusinessData business, ObligationData obligations, GuideLibrary guides, IStringLocalizer<SharedResource> t,
    Complice.Web.Tools.ToolResultEmailer emailer) : PageModel
{
    [BindProperty(SupportsGet = true)] public Dictionary<string, string?> Answers { get; set; } = new();

    public IReadOnlyList<ProfileQuestion> Questions { get; private set; } = [];
    public IReadOnlyList<Obligation>? Results { get; private set; }

    /// <summary>Free guides an answer points to, such as "yes" to subcontractors (roadmap #77).</summary>
    public IReadOnlyList<Guide> Guides { get; private set; } = [];
    public bool OutsideProvince { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    private const string QuizSubcontractors = "subcontractors";

    /// <summary>Where "start my trial" goes after sign-in: business setup with these answers.</summary>
    public string SetupUrl => $"/{Culture}/app/business?" + string.Join("&",
        Answers.Where(a => a.Value is not null).Select(a => $"{Uri.EscapeDataString($"Answers[{a.Key}]")}={Uri.EscapeDataString(a.Value!)}"));

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var jurisdiction = RequestJurisdiction.Get(HttpContext);
        Questions = await business.ListQuestionsAsync(jurisdiction, cancellationToken);
        if (Questions.Count == 0) return NotFound();
        if (Answers.Count == 0) return Page();   // first visit: the questions only

        var answers = new Dictionary<string, string>();
        foreach (var question in Questions)
        {
            var picked = Answers.GetValueOrDefault(question.QuestionCode);
            if (question.Options.Any(o => o.OptionCode == picked)) answers[question.QuestionCode] = picked!;
            else ModelState.AddModelError($"Answers[{question.QuestionCode}]", t["AnswerRequired"]);
        }
        if (!ModelState.IsValid) return Page();

        // Keep only real answers, so the setup link never carries anything else.
        Answers = answers.ToDictionary(a => a.Key, a => (string?)a.Value);
        OutsideProvince = answers.GetValueOrDefault("all_in_province") == "no";
        Results = await obligations.ForAnswersAsync(jurisdiction, answers, cancellationToken: cancellationToken);
        Guides = guides.ForAnswers(jurisdiction, answers);
        HttpContext.CountTool("which_rules");
        // How many quiz takers hire subcontractors, before building epic #76 (roadmap #77). Answers only, no person.
        if (answers.TryGetValue(QuizSubcontractors, out var hires)) HttpContext.CountQuizAnswer(QuizSubcontractors, hires);
        return Page();
    }

    /// <summary>"Email me this result": recomputes the result from the posted inputs, then emails it.</summary>
    public async Task<IActionResult> OnPostEmailAsync(string? email, bool newsletter, CancellationToken cancellationToken)
    {
        var page = await OnGetAsync(cancellationToken);
        if (Results is null) return page;
        await emailer.RespondAsync(this, "which_rules", "/Pages/Tools/_WhichRulesResult.cshtml", t["QuizTitle"], email, newsletter, true, cancellationToken);
        return page;
    }
}
