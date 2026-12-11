namespace Complice.Core.Tools;

public sealed record PublicHoliday(string Code, DateOnly Date);

/// <summary>The 9 Ontario public holidays under the Employment Standards Act, 2000 (Civic Holiday and Easter Monday are not).</summary>
public static class PublicHolidays
{
    public static readonly string[] Codes =
        ["new_year", "family_day", "good_friday", "victoria_day", "canada_day", "labour_day", "thanksgiving", "christmas", "boxing_day"];

    public static IReadOnlyList<PublicHoliday> For(int year) =>
    [
        new("new_year", new DateOnly(year, 1, 1)),
        new("family_day", NthWeekday(year, 2, DayOfWeek.Monday, 3)),
        new("good_friday", EasterSunday(year).AddDays(-2)),
        new("victoria_day", MondayBefore(new DateOnly(year, 5, 25))),
        new("canada_day", new DateOnly(year, 7, 1)),
        new("labour_day", NthWeekday(year, 9, DayOfWeek.Monday, 1)),
        new("thanksgiving", NthWeekday(year, 10, DayOfWeek.Monday, 2)),
        new("christmas", new DateOnly(year, 12, 25)),
        new("boxing_day", new DateOnly(year, 12, 26)),
    ];

    /// <summary>The holiday on that date, or null when the date is not an Ontario public holiday.</summary>
    public static PublicHoliday? On(DateOnly date) => For(date.Year).FirstOrDefault(h => h.Date == date);

    /// <summary>Gregorian Easter Sunday (anonymous Gregorian algorithm).</summary>
    public static DateOnly EasterSunday(int year)
    {
        int a = year % 19, b = year / 100, c = year % 100, d = b / 4, e = b % 4;
        int f = (b + 8) / 25, g = (b - f + 1) / 3, h = (19 * a + b - d - g + 15) % 30;
        int i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451;
        int month = (h + l - 7 * m + 114) / 31, day = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(year, month, day);
    }

    private static DateOnly NthWeekday(int year, int month, DayOfWeek day, int n)
    {
        var first = new DateOnly(year, month, 1);
        return first.AddDays(((int)day - (int)first.DayOfWeek + 7) % 7 + 7 * (n - 1));
    }

    /// <summary>The last Monday strictly before the date (Victoria Day: the Monday before May 25).</summary>
    private static DateOnly MondayBefore(DateOnly date)
    {
        var back = ((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        return date.AddDays(-(back == 0 ? 7 : back));
    }
}

/// <param name="Pay">Public holiday pay: (regular wages + vacation pay in the 4 work weeks) ÷ 20.</param>
/// <param name="PeriodStart">First day of the 4 work weeks before the work week of the holiday.</param>
/// <param name="PeriodEnd">Last day of those 4 work weeks.</param>
/// <param name="WorkedPay">Regular pay for the hours worked on the holiday, when hours and rate are given.</param>
/// <param name="PremiumPay">Premium pay (1½ times the regular rate) for the hours worked on the holiday.</param>
public sealed record HolidayPayResult(
    PublicHoliday Holiday, decimal Pay, DateOnly PeriodStart, DateOnly PeriodEnd, decimal? WorkedPay, decimal? PremiumPay)
{
    public bool Worked => WorkedPay is not null;
}

public static class HolidayPayCalculator
{
    public const decimal Divisor = 20m;
    public const decimal PremiumRate = 1.5m;

    /// <summary>The 4 work weeks before the work week that holds the holiday, for a work week starting on <paramref name="weekStart"/>.</summary>
    public static (DateOnly Start, DateOnly End) Period(DateOnly holiday, DayOfWeek weekStart = DayOfWeek.Sunday)
    {
        var weekOfHoliday = holiday.AddDays(-(((int)holiday.DayOfWeek - (int)weekStart + 7) % 7));
        return (weekOfHoliday.AddDays(-28), weekOfHoliday.AddDays(-1));
    }

    /// <summary>
    /// Ontario public holiday pay: regular wages earned plus vacation pay payable in the 4 work weeks before the work week
    /// of the holiday, divided by 20. When the employee works on the holiday, also the regular pay and the premium pay for
    /// those hours, so both choices the law allows can be compared.
    /// </summary>
    public static HolidayPayResult Calculate(
        PublicHoliday holiday, decimal regularWages, decimal vacationPay, decimal? hoursWorked = null, decimal? hourlyRate = null,
        DayOfWeek weekStart = DayOfWeek.Sunday)
    {
        if (regularWages < 0 || vacationPay < 0) throw new ArgumentOutOfRangeException(nameof(regularWages));
        var (start, end) = Period(holiday.Date, weekStart);
        var pay = Math.Round((regularWages + vacationPay) / Divisor, 2);
        decimal? worked = null, premium = null;
        if (hoursWorked is { } hours && hourlyRate is { } rate)
        {
            worked = Math.Round(hours * rate, 2);
            premium = Math.Round(hours * rate * PremiumRate, 2);
        }
        return new HolidayPayResult(holiday, pay, start, end, worked, premium);
    }
}
