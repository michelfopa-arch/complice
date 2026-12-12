using Complice.Web.Monitoring;
using Complice.Core.Tools;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.Tools;

/// <summary>Free public calculator: Ontario minimum vacation time and vacation pay. GET form, nothing stored.</summary>
[EnableRateLimiting("tools")]
public class VacationPayModel(IStringLocalizer<SharedResource> t, Complice.Web.Tools.ToolResultEmailer emailer) : PageModel
{
    /// <summary>"under5" or "5plus".</summary>
    [BindProperty(SupportsGet = true)] public string? Service { get; set; }
    [BindProperty(SupportsGet = true)] public string? Wages { get; set; }

    public VacationResult? Result { get; private set; }
    public decimal? GrossWages { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public IActionResult OnGet()
    {
        if (RequestJurisdiction.Get(HttpContext) != "ON") return NotFound();
        if (Service is null && Wages is null) return Page();

        if (Service is not ("under5" or "5plus")) ModelState.AddModelError(nameof(Service), t["AnswerRequired"]);
        decimal? wages = null;
        if (!string.IsNullOrWhiteSpace(Wages))
        {
            wages = EmploymentCalculators.ParseAmount(Wages);
            if (wages is null) ModelState.AddModelError(nameof(Wages), t["CalcAmountInvalid"]);
        }
        if (!ModelState.IsValid) return Page();

        GrossWages = wages;
        Result = EmploymentCalculators.Vacation(Service == "5plus", wages);
        HttpContext.CountTool("vacation_pay");
        return Page();
    }

    /// <summary>"Email me this result": recomputes the result from the posted inputs, then emails it.</summary>
    public async Task<IActionResult> OnPostEmailAsync(string? email, bool newsletter, CancellationToken cancellationToken)
    {
        var page = OnGet();
        if (Result is null) return page;
        await emailer.RespondAsync(this, "vacation_pay", "/Pages/Tools/_VacationResult.cshtml", t["VacTitle"], email, newsletter, true, cancellationToken);
        return page;
    }
}
