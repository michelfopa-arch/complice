using Complice.Web.Monitoring;
using System.Globalization;
using Complice.Core.Tools;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.Tools;

/// <summary>Free public calculator: Ontario public holiday pay. GET form, nothing stored.</summary>
[EnableRateLimiting("tools")]
public class HolidayPayModel(IStringLocalizer<SharedResource> t, Complice.Web.Tools.ToolResultEmailer emailer) : PageModel
{
    /// <summary>The holiday's date, yyyy-MM-dd.</summary>
    [BindProperty(SupportsGet = true)] public string? Holiday { get; set; }
    [BindProperty(SupportsGet = true)] public string? Wages { get; set; }
    [BindProperty(SupportsGet = true)] public string? Vacation { get; set; }
    /// <summary>First day of the work week, 0 = Sunday to 6 = Saturday.</summary>
    [BindProperty(SupportsGet = true)] public int WeekStart { get; set; }
    /// <summary>"yes" when the employee works on the holiday.</summary>
    [BindProperty(SupportsGet = true)] public string? Worked { get; set; }
    [BindProperty(SupportsGet = true)] public string? Hours { get; set; }
    [BindProperty(SupportsGet = true)] public string? Rate { get; set; }

    public HolidayPayResult? Result { get; private set; }
    public decimal? HoursWorked { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    /// <summary>This year's and next year's holidays, for the list.</summary>
    public IReadOnlyList<PublicHoliday> Choices { get; } =
        [.. PublicHolidays.For(DateTime.Today.Year), .. PublicHolidays.For(DateTime.Today.Year + 1)];

    /// <summary>The holiday to select when the form is empty: the next one.</summary>
    public string DefaultHoliday => Choices.First(h => h.Date >= DateOnly.FromDateTime(DateTime.Today)).Date.ToString("yyyy-MM-dd");

    public IActionResult OnGet()
    {
        if (RequestJurisdiction.Get(HttpContext) != "ON") return NotFound();
        if (Holiday is null && Wages is null) return Page();

        PublicHoliday? holiday = null;
        if (DateOnly.TryParseExact(Holiday, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            holiday = PublicHolidays.On(date);
        if (holiday is null) ModelState.AddModelError(nameof(Holiday), t["HolPickHoliday"]);

        var wages = EmploymentCalculators.ParseAmount(Wages);
        if (wages is null) ModelState.AddModelError(nameof(Wages), t["CalcAmountInvalid"]);

        decimal vacation = 0;
        if (!string.IsNullOrWhiteSpace(Vacation))
        {
            if (EmploymentCalculators.ParseAmount(Vacation) is { } v) vacation = v;
            else ModelState.AddModelError(nameof(Vacation), t["CalcAmountInvalid"]);
        }
        if (WeekStart is < 0 or > 6) WeekStart = 0;

        decimal? hours = null, rate = null;
        if (Worked == "yes")
        {
            hours = EmploymentCalculators.ParseAmount(Hours);
            if (hours is null or 0 or > 24) ModelState.AddModelError(nameof(Hours), t["HolHoursInvalid"]);
            rate = EmploymentCalculators.ParseAmount(Rate);
            if (rate is null) ModelState.AddModelError(nameof(Rate), t["CalcAmountInvalid"]);
        }
        if (!ModelState.IsValid) return Page();

        HoursWorked = hours;
        Result = HolidayPayCalculator.Calculate(holiday!, wages!.Value, vacation, hours, rate, (DayOfWeek)WeekStart);
        HttpContext.CountTool("holiday_pay");
        return Page();
    }

    /// <summary>"Email me this result": recomputes the result from the posted inputs, then emails it.</summary>
    public async Task<IActionResult> OnPostEmailAsync(string? email, bool newsletter, CancellationToken cancellationToken)
    {
        var page = OnGet();
        if (Result is null) return page;
        await emailer.RespondAsync(this, "holiday_pay", "/Pages/Tools/_HolidayResult.cshtml", t["HolTitle"], email, newsletter, true, cancellationToken);
        return page;
    }
}
