using Complice.Web.Monitoring;
using Complice.Core.Tools;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.Tools;

/// <summary>Free public calculator on the Québec site (roadmap #31): minimum vacation and vacation indemnity. GET form, nothing stored.</summary>
[EnableRateLimiting("tools")]
public class QuebecVacationPayModel(IStringLocalizer<SharedResource> t, Complice.Web.Tools.ToolResultEmailer emailer) : PageModel
{
    /// <summary>"under1", "1to3" or "3plus": continuous service at the end of the reference year.</summary>
    [BindProperty(SupportsGet = true)] public string? Service { get; set; }
    /// <summary>Full months of service, for under 1 year.</summary>
    [BindProperty(SupportsGet = true)] public int? Months { get; set; }
    [BindProperty(SupportsGet = true)] public string? Wages { get; set; }

    public QuebecVacationResult? Result { get; private set; }
    public decimal? GrossWages { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public IActionResult OnGet()
    {
        if (RequestJurisdiction.Get(HttpContext) != "QC") return NotFound();
        if (Service is null && Wages is null) return Page();

        QuebecVacationService? service = Service switch
        {
            "under1" => QuebecVacationService.UnderOneYear,
            "1to3" => QuebecVacationService.OneToThreeYears,
            "3plus" => QuebecVacationService.ThreeYearsOrMore,
            _ => null,
        };
        if (service is null) ModelState.AddModelError(nameof(Service), t["AnswerRequired"]);
        if (service == QuebecVacationService.UnderOneYear && Months is not (>= 0 and <= 11))
            ModelState.AddModelError(nameof(Months), t["QcVacMonthsInvalid"]);
        decimal? wages = null;
        if (!string.IsNullOrWhiteSpace(Wages))
        {
            wages = EmploymentCalculators.ParseAmount(Wages);
            if (wages is null) ModelState.AddModelError(nameof(Wages), t["CalcAmountInvalid"]);
        }
        if (!ModelState.IsValid) return Page();

        GrossWages = wages;
        Result = QuebecCalculators.Vacation(service!.Value, Months ?? 0, wages);
        HttpContext.CountTool("vacation_pay");
        return Page();
    }

    /// <summary>"Email me this result": recomputes the result from the posted inputs, then emails it.</summary>
    public async Task<IActionResult> OnPostEmailAsync(string? email, bool newsletter, CancellationToken cancellationToken)
    {
        var page = OnGet();
        if (Result is null) return page;
        await emailer.RespondAsync(this, "vacation_pay", "/Pages/Tools/_QuebecVacationResult.cshtml", t["QcVacTitle"], email, newsletter, true, cancellationToken);
        return page;
    }
}
