using Complice.Core.Email;
using Complice.Core.Jurisdictions;
using Complice.Core.Suggestions;
using Complice.Core.Support;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages;

/// <summary>
/// Visitors suggest a question for a new public page (roadmap #10). Stored without any name or email, with a notice to the support address;
/// the thank-you page offers the newsletter to hear about new pages.
/// </summary>
[EnableRateLimiting("suggest")]
public class SuggestQuestionModel(SuggestionData suggestions, SupportOptions support, JurisdictionOptions jurisdictions, OutboxSignal outbox, IStringLocalizer<SharedResource> t, ILogger<SuggestQuestionModel> logger) : PageModel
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

        var jurisdiction = RequestJurisdiction.Get(HttpContext);
        var notice = string.IsNullOrWhiteSpace(support.Email) ? null
            : SuggestionData.Notice(support.Email, jurisdiction, Culture, question, PagePath, jurisdictions.BaseUrls.GetValueOrDefault(jurisdiction));
        var outcome = await suggestions.CreateAsync(jurisdiction, Culture, question, PagePath, notice, cancellationToken);
        if (outcome == SuggestOutcome.Busy)
        {
            logger.LogWarning("Suggested question refused: the hourly cap is reached.");
            Error = t["SuggestBusy"];
            ViewData["SuggestText"] = question;
            return Page();
        }
        if (notice is not null) outbox.Notify();
        return RedirectToPage(new { culture = Culture, sent = true });
    }
}
