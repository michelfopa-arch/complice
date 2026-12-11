using Complice.Core.Suggestions;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages;

/// <summary>
/// Visitors suggest a question for a new public page (roadmap #10). Stored without any name or email;
/// the thank-you page offers the newsletter to hear about new pages.
/// </summary>
[EnableRateLimiting("suggest")]
public class SuggestQuestionModel(SuggestionData suggestions, IStringLocalizer<SharedResource> t, ILogger<SuggestQuestionModel> logger) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public bool Sent { get; private set; }
    public string? Error { get; private set; }

    [BindProperty] public string? Question { get; set; }
    [BindProperty] public string? PagePath { get; set; }

    /// <summary>Hidden from people; a value means a bot filled in the form.</summary>
    [BindProperty] public string? Website { get; set; }

    public void OnGet(bool sent = false) => Sent = sent;

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(Website)) return RedirectToPage(new { culture = Culture, sent = true });

        if (!SuggestionData.TryClean(Question, out var question))
        {
            Error = t["SuggestTooShort"];
            ViewData["SuggestText"] = Question;
            return Page();
        }

        var outcome = await suggestions.CreateAsync(RequestJurisdiction.Get(HttpContext), Culture, question, PagePath, cancellationToken);
        if (outcome == SuggestOutcome.Busy)
        {
            logger.LogWarning("Suggested question refused: the hourly cap is reached.");
            Error = t["SuggestBusy"];
            ViewData["SuggestText"] = question;
            return Page();
        }
        return RedirectToPage(new { culture = Culture, sent = true });
    }
}
