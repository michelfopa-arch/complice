using Complice.Web.Monitoring;
using System.Globalization;
using Complice.Core.Tools;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.Tools;

/// <summary>Free public calculator: Ontario minimum notice, termination pay and severance pay. GET form, nothing stored.</summary>
[EnableRateLimiting("tools")]
public class TerminationPayModel(IStringLocalizer<SharedResource> t, Complice.Web.Tools.ToolResultEmailer emailer) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Start { get; set; }
    [BindProperty(SupportsGet = true)] public string? End { get; set; }

    /// <summary>The day the written notice is given; empty when the employer pays instead of notice.</summary>
    [BindProperty(SupportsGet = true)] public string? NoticeGiven { get; set; }

    [BindProperty(SupportsGet = true)] public string? Wages { get; set; }
    [BindProperty(SupportsGet = true)] public Answer Payroll { get; set; }

    public TerminationResult? Result { get; private set; }
    public decimal? WeeklyWages { get; private set; }
    public string Culture => Cultures.Current(HttpContext);
    public bool Submitted => Start is not null || End is not null;

    public IActionResult OnGet()
    {
        if (RequestJurisdiction.Get(HttpContext) != "ON") return NotFound();
        if (!Submitted) return Page();

        var today = OntarioClock.Today;
        var start = ParseDate(Start);
        var end = ParseDate(End);
        if (start is null || start < new DateOnly(1950, 1, 1) || start > today.AddYears(1)) ModelState.AddModelError(nameof(Start), t["CalcDateInvalid"]);
        if (end is null || end > today.AddYears(2)) ModelState.AddModelError(nameof(End), t["CalcDateInvalid"]);
        else if (start is not null && end < start) ModelState.AddModelError(nameof(End), t["CalcEndBeforeStart"]);

        var noticeGiven = ParseDate(NoticeGiven);
        if (!string.IsNullOrWhiteSpace(NoticeGiven) && (noticeGiven is null || noticeGiven < start || noticeGiven > end))
            ModelState.AddModelError(nameof(NoticeGiven), t["TermNoticeGivenInvalid"]);

        if (!string.IsNullOrWhiteSpace(Wages))
        {
            WeeklyWages = EmploymentCalculators.ParseAmount(Wages);
            if (WeeklyWages is null) ModelState.AddModelError(nameof(Wages), t["CalcAmountInvalid"]);
        }
        if (!ModelState.IsValid) return Page();

        Result = EmploymentCalculators.Termination(start!.Value, end!.Value, WeeklyWages, Payroll, noticeGiven);
        HttpContext.CountTool("termination_pay");
        return Page();
    }

    private static DateOnly? ParseDate(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    /// <summary>"Email me this result": recomputes the result from the posted inputs, then emails it.</summary>
    public async Task<IActionResult> OnPostEmailAsync(string? email, bool newsletter, CancellationToken cancellationToken)
    {
        var page = OnGet();
        if (Result is null) return page;
        await emailer.RespondAsync(this, "termination_pay", "/Pages/Tools/_TerminationResult.cshtml", t["TermTitle"], email, newsletter, true, cancellationToken);
        return page;
    }
}
