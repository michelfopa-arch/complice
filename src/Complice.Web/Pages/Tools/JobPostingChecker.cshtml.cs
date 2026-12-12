using Complice.Web.Monitoring;
using Complice.Core.Tools;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.Tools;

/// <summary>
/// Free public tool: reads a job posting against Ontario's public job posting rules (in force January 1, 2026).
/// Anonymous, nothing stored; it brings owners in from search.
/// </summary>
[EnableRateLimiting("tools")]
public class JobPostingCheckerModel(IStringLocalizer<SharedResource> text, Complice.Web.Tools.ToolResultEmailer emailer) : PageModel
{
    [BindProperty] public string? Posting { get; set; }
    [BindProperty] public Answer TwentyFiveOrMore { get; set; }
    [BindProperty] public Answer UsesAi { get; set; }

    public PostingReport? Report { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    // Ontario rules: other provinces get their own tools later.
    private bool Available => RequestJurisdiction.Get(HttpContext) == "ON";

    public IActionResult OnGet() => Available ? Page() : NotFound();

    public IActionResult OnPost()
    {
        if (!Available) return NotFound();

        var posting = Posting?.Trim() ?? "";
        if (posting.Length < JobPostingChecker.MinLength)
        {
            ModelState.AddModelError(nameof(Posting), text["JobCheckTooShort"]);
            return Page();
        }

        Report = JobPostingChecker.Check(posting, TwentyFiveOrMore, UsesAi);
        HttpContext.CountTool("job_posting");
        return Page();
    }

    /// <summary>"Email me this result": recomputes the result from the posted inputs, then emails it.</summary>
    public async Task<IActionResult> OnPostEmailAsync(string? email, bool newsletter, CancellationToken cancellationToken)
    {
        var page = OnPost();
        if (Report is null) return page;
        await emailer.RespondAsync(this, "job_posting", "/Pages/Tools/_JobPostingResult.cshtml", text["JobCheckTitle"], email, newsletter, false, cancellationToken);
        return page;
    }
}
