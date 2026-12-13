using Complice.Core.Tools;

namespace Complice.Tests;

/// <summary>The Québec labour standards calculators (roadmap #31). No database.</summary>
public class QuebecCalculatorTests
{
    [Theory]
    [InlineData("2026-01-05", "2026-04-04", 0)]     // under 3 months
    [InlineData("2026-01-05", "2026-04-05", 1)]     // 3 months
    [InlineData("2025-01-05", "2026-01-05", 2)]     // 1 year
    [InlineData("2021-01-05", "2026-01-04", 2)]     // just under 5 years
    [InlineData("2021-01-05", "2026-01-05", 4)]     // 5 years
    [InlineData("2016-01-05", "2026-01-05", 8)]     // 10 years
    [InlineData("1990-01-05", "2026-01-05", 8)]
    public void Notice_follows_the_table_by_continuous_service(string start, string end, int weeks) =>
        Assert.Equal(weeks, QuebecCalculators.Notice(DateOnly.Parse(start), DateOnly.Parse(end), null).Weeks);

    [Fact]
    public void The_notice_indemnity_is_the_regular_wages_for_the_weeks_and_the_recourse_starts_at_2_years()
    {
        var result = QuebecCalculators.Notice(new DateOnly(2020, 3, 1), new DateOnly(2026, 3, 1), 800m);
        Assert.Equal((4, 3200m, true), (result.Weeks, result.Indemnity, result.DismissalRecourse));
        Assert.False(QuebecCalculators.Notice(new DateOnly(2025, 3, 1), new DateOnly(2026, 3, 1), null).DismissalRecourse);
        Assert.Throws<ArgumentException>(() => QuebecCalculators.Notice(new DateOnly(2026, 3, 1), new DateOnly(2026, 2, 1), null));
    }

    [Fact]
    public void Vacation_is_a_day_a_month_then_2_weeks_at_4_percent_then_3_weeks_at_6_percent_from_3_years()
    {
        var young = QuebecCalculators.Vacation(QuebecVacationService.UnderOneYear, 7, 20_000m);
        Assert.Equal((7, 0.04m, 800m), (young.Days!.Value, young.Rate, young.Pay!.Value));
        Assert.Equal(10, QuebecCalculators.Vacation(QuebecVacationService.UnderOneYear, 11, null).Days);

        var middle = QuebecCalculators.Vacation(QuebecVacationService.OneToThreeYears, 0, 40_000m);
        Assert.Equal((null, 2, 0.04m, 1600m), (middle.Days, middle.Weeks, middle.Rate, middle.Pay!.Value));

        var senior = QuebecCalculators.Vacation(QuebecVacationService.ThreeYearsOrMore, 0, 50_000m);
        Assert.Equal((3, 0.06m, 3000m), (senior.Weeks, senior.Rate, senior.Pay!.Value));
    }

    [Fact]
    public void The_Quebec_holidays_of_2026_and_2028()
    {
        var holidays = QuebecHolidays.For(2026).ToDictionary(h => h.Code, h => h.Date);
        Assert.Equal(QuebecHolidays.Codes, holidays.Keys);
        Assert.Equal(new DateOnly(2026, 4, 3), holidays["good_friday"]);
        Assert.Equal(new DateOnly(2026, 4, 6), holidays["easter_monday"]);
        Assert.Equal(new DateOnly(2026, 5, 18), holidays["patriots_day"]);
        Assert.Equal(new DateOnly(2026, 6, 24), holidays[QuebecHolidays.NationalHoliday]);
        Assert.Equal(new DateOnly(2026, 7, 1), holidays["canada_day"]);
        Assert.Equal(new DateOnly(2026, 9, 7), holidays["labour_day"]);
        Assert.Equal(new DateOnly(2026, 10, 12), holidays["thanksgiving"]);

        // July 1, 2029 is a Sunday: Canada Day is July 2. Boxing Day and Family Day are not Québec holidays.
        Assert.Equal(new DateOnly(2029, 7, 2), QuebecHolidays.For(2029).Single(h => h.Code == "canada_day").Date);
        Assert.Null(QuebecHolidays.On(new DateOnly(2026, 12, 26)));
        Assert.Null(QuebecHolidays.On(new DateOnly(2026, 2, 16)));
    }

    [Fact]
    public void The_holiday_indemnity_is_a_twentieth_of_4_weeks_and_work_that_day_is_paid_on_top()
    {
        var christmas = QuebecHolidays.On(new DateOnly(2026, 12, 25))!;
        var result = QuebecCalculators.Holiday(christmas, 4000m);
        Assert.Equal(200m, result.Indemnity);
        Assert.Equal((new DateOnly(2026, 11, 22), new DateOnly(2026, 12, 19)), (result.PeriodStart, result.PeriodEnd));
        Assert.False(result.Worked);

        var worked = QuebecCalculators.Holiday(QuebecHolidays.On(new DateOnly(2026, 6, 24))!, 3000m, 8m, 25m);
        Assert.Equal((150m, 200m, true), (worked.Indemnity, worked.WorkedPay!.Value, worked.IsNationalHoliday));
    }
}
