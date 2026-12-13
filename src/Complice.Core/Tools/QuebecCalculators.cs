namespace Complice.Core.Tools;

/// <summary>Continuous service at the end of the reference year, as the Québec vacation table counts it.</summary>
public enum QuebecVacationService { UnderOneYear, OneToThreeYears, ThreeYearsOrMore }

/// <param name="Days">Under 1 year of service: 1 day per full month, up to 10 (2 weeks). Otherwise null.</param>
public sealed record QuebecVacationResult(QuebecVacationService Service, int? Days, int Weeks, decimal Rate, decimal? Pay);

/// <param name="Weeks">Weeks of written notice: 0 under 3 months of continuous service.</param>
/// <param name="Indemnity">The regular wages for those weeks, owed when the notice is not given.</param>
/// <param name="DismissalRecourse">2 years of continuous service or more: a complaint can be filed against a dismissal made without good and sufficient cause.</param>
public sealed record QuebecNoticeResult(ServiceLength Service, int Weeks, decimal? Indemnity, bool DismissalRecourse);

/// <param name="Indemnity">1/20 of the wages earned, overtime excluded, in the 4 complete pay weeks before the week of the holiday.</param>
/// <param name="WorkedPay">The regular pay for the hours worked on the holiday, owed on top of the indemnity or of a paid day off.</param>
public sealed record QuebecHolidayResult(PublicHoliday Holiday, decimal Indemnity, DateOnly PeriodStart, DateOnly PeriodEnd, decimal? WorkedPay)
{
    public bool Worked => WorkedPay is not null;
    public bool IsNationalHoliday => Holiday.Code == QuebecHolidays.NationalHoliday;
}

/// <summary>
/// Québec Act respecting labour standards (and the National Holiday Act for June 24) minimums, as the CNESST explains
/// them (checked December 2026). Information only: contracts, collective agreements and decrees can give more.
/// </summary>
public static class QuebecCalculators
{
    public const int MaxDaysUnderOneYear = 10;
    public const int DismissalRecourseYears = 2;

    /// <summary>Under 1 year: 1 day per full month (up to 2 weeks) and 4%; 1 to under 3 years: 2 weeks and 4%; 3 years or more: 3 weeks and 6%.</summary>
    public static QuebecVacationResult Vacation(QuebecVacationService service, int fullMonths, decimal? grossWages)
    {
        var rate = service == QuebecVacationService.ThreeYearsOrMore ? 0.06m : 0.04m;
        int? days = service == QuebecVacationService.UnderOneYear ? Math.Clamp(fullMonths, 0, MaxDaysUnderOneYear) : null;
        var weeks = service switch
        {
            QuebecVacationService.ThreeYearsOrMore => 3,
            QuebecVacationService.OneToThreeYears => 2,
            _ => 0,
        };
        return new QuebecVacationResult(service, days, weeks, rate, grossWages is { } wages ? Math.Round(wages * rate, 2) : null);
    }

    /// <summary>Written notice: none under 3 months; 1 week under 1 year; 2 weeks under 5 years; 4 weeks under 10 years; 8 weeks from 10 years.</summary>
    public static int NoticeWeeks(ServiceLength service) => service switch
    {
        { TotalMonths: < 3 } => 0,
        { Years: < 1 } => 1,
        { Years: < 5 } => 2,
        { Years: < 10 } => 4,
        _ => 8,
    };

    public static QuebecNoticeResult Notice(DateOnly start, DateOnly end, decimal? weeklyWages)
    {
        if (end < start) throw new ArgumentException("The end date is before the start date.", nameof(end));
        var service = ServiceLength.Between(start, end);
        var weeks = NoticeWeeks(service);
        return new QuebecNoticeResult(service, weeks, weeklyWages is { } wages ? Math.Round(wages * weeks, 2) : null,
            service.Years >= DismissalRecourseYears);
    }

    /// <summary>
    /// The holiday indemnity: 1/20 of the wages earned (overtime excluded) in the 4 complete pay weeks before the week of
    /// the holiday. When the employee works that day, also the regular pay for the hours worked.
    /// </summary>
    public static QuebecHolidayResult Holiday(PublicHoliday holiday, decimal wages, decimal? hoursWorked = null, decimal? hourlyRate = null,
        DayOfWeek weekStart = DayOfWeek.Sunday)
    {
        if (wages < 0) throw new ArgumentOutOfRangeException(nameof(wages));
        var (start, end) = HolidayPayCalculator.Period(holiday.Date, weekStart);
        decimal? worked = hoursWorked is { } hours && hourlyRate is { } rate ? Math.Round(hours * rate, 2) : null;
        return new QuebecHolidayResult(holiday, Math.Round(wages / HolidayPayCalculator.Divisor, 2), start, end, worked);
    }
}

/// <summary>
/// The 8 Québec statutory holidays. Good Friday or Easter Monday, at the employer's choice: both are listed, only one is
/// a holiday. Canada Day moves to July 2 when July 1 is a Sunday. June 24 (National Holiday) has its own Act.
/// </summary>
public static class QuebecHolidays
{
    public const string NationalHoliday = "national_holiday";

    public static readonly string[] Codes =
        ["new_year", "good_friday", "easter_monday", "patriots_day", NationalHoliday, "canada_day", "labour_day", "thanksgiving", "christmas"];

    public static IReadOnlyList<PublicHoliday> For(int year)
    {
        var easter = PublicHolidays.EasterSunday(year);
        var canada = new DateOnly(year, 7, 1);
        var ontario = PublicHolidays.For(year).ToDictionary(h => h.Code, h => h.Date);
        return
        [
            new("new_year", new DateOnly(year, 1, 1)),
            new("good_friday", easter.AddDays(-2)),
            new("easter_monday", easter.AddDays(1)),
            new("patriots_day", ontario["victoria_day"]),   // the Monday before May 25, as Victoria Day
            new(NationalHoliday, new DateOnly(year, 6, 24)),
            new("canada_day", canada.DayOfWeek == DayOfWeek.Sunday ? canada.AddDays(1) : canada),
            new("labour_day", ontario["labour_day"]),
            new("thanksgiving", ontario["thanksgiving"]),
            new("christmas", new DateOnly(year, 12, 25)),
        ];
    }

    /// <summary>The holiday on that date, or null when the date is not a Québec statutory holiday.</summary>
    public static PublicHoliday? On(DateOnly date) => For(date.Year).FirstOrDefault(h => h.Date == date);
}
