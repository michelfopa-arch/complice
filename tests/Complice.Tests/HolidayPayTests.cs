using Complice.Core.Tools;

namespace Complice.Tests;

/// <summary>Ontario public holiday dates and public holiday pay.</summary>
public class HolidayPayTests
{
    private static DateOnly D(int y, int m, int d) => new(y, m, d);

    [Fact]
    public void Lists_the_nine_ontario_holidays_of_2026()
    {
        Assert.Equal(
            [D(2026, 1, 1), D(2026, 2, 16), D(2026, 4, 3), D(2026, 5, 18), D(2026, 7, 1), D(2026, 9, 7), D(2026, 10, 12), D(2026, 12, 25), D(2026, 12, 26)],
            PublicHolidays.For(2026).Select(h => h.Date));
        Assert.Equal(PublicHolidays.Codes, PublicHolidays.For(2026).Select(h => h.Code));
    }

    [Fact]
    public void Lists_the_moving_holidays_of_2027()
    {
        var days = PublicHolidays.For(2027).ToDictionary(h => h.Code, h => h.Date);
        Assert.Equal(D(2027, 2, 15), days["family_day"]);
        Assert.Equal(D(2027, 3, 26), days["good_friday"]);
        Assert.Equal(D(2027, 5, 24), days["victoria_day"]);
        Assert.Equal(D(2027, 9, 6), days["labour_day"]);
        Assert.Equal(D(2027, 10, 11), days["thanksgiving"]);
    }

    [Theory]
    [InlineData(2024, 3, 31)]
    [InlineData(2025, 4, 20)]
    [InlineData(2026, 4, 5)]
    [InlineData(2028, 4, 16)]
    [InlineData(2038, 4, 25)]
    public void Finds_easter_sunday(int year, int month, int day) =>
        Assert.Equal(D(year, month, day), PublicHolidays.EasterSunday(year));

    [Fact]
    public void Recognises_only_public_holidays()
    {
        Assert.Equal("canada_day", PublicHolidays.On(D(2027, 7, 1))?.Code);
        Assert.Null(PublicHolidays.On(D(2026, 8, 3)));   // Civic Holiday is not an ESA public holiday
        Assert.Null(PublicHolidays.On(D(2026, 4, 6)));   // nor Easter Monday
    }

    [Fact]
    public void Period_is_the_four_work_weeks_before_the_week_of_the_holiday()
    {
        // Canada Day 2026 is a Wednesday; its Sunday-to-Saturday week starts June 28.
        Assert.Equal((D(2026, 5, 31), D(2026, 6, 27)), HolidayPayCalculator.Period(D(2026, 7, 1)));
        // A Monday-to-Sunday work week.
        Assert.Equal((D(2026, 6, 1), D(2026, 6, 28)), HolidayPayCalculator.Period(D(2026, 7, 1), DayOfWeek.Monday));
        // The holiday on the first day of the work week.
        Assert.Equal((D(2026, 8, 10), D(2026, 9, 6)), HolidayPayCalculator.Period(D(2026, 9, 7), DayOfWeek.Monday));
    }

    [Theory]
    [InlineData(4000, 0, 200)]       // the ministry's examples
    [InlineData(2000, 2000, 200)]
    [InlineData(1234.56, 49.38, 64.20)]
    public void Pay_is_wages_plus_vacation_pay_divided_by_20(double wages, double vacation, double pay)
    {
        var result = HolidayPayCalculator.Calculate(PublicHolidays.On(D(2026, 12, 25))!, (decimal)wages, (decimal)vacation);
        Assert.Equal((decimal)pay, result.Pay);
        Assert.False(result.Worked);
    }

    [Fact]
    public void Working_on_the_holiday_shows_regular_and_premium_pay()
    {
        var result = HolidayPayCalculator.Calculate(PublicHolidays.On(D(2026, 9, 7))!, 3_200m, 0m, 8m, 20m);
        Assert.Equal(160m, result.Pay);
        Assert.Equal(160m, result.WorkedPay);
        Assert.Equal(240m, result.PremiumPay);
    }
}
