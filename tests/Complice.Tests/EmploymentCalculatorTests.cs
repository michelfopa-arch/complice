using Complice.Core.Tools;

namespace Complice.Tests;

/// <summary>Ontario ESA minimums for termination notice, severance and vacation.</summary>
public class EmploymentCalculatorTests
{
    private static DateOnly D(int y, int m, int d) => new(y, m, d);

    [Theory]
    [InlineData(2020, 1, 15, 2026, 7, 15, 6, 6)]
    [InlineData(2020, 1, 15, 2026, 7, 14, 6, 5)]
    [InlineData(2026, 1, 31, 2026, 2, 28, 0, 1)]   // last day of a shorter month completes the month
    [InlineData(2026, 3, 1, 2026, 3, 1, 0, 0)]
    public void Counts_completed_years_and_months(int sy, int sm, int sd, int ey, int em, int ed, int years, int months)
    {
        var service = ServiceLength.Between(D(sy, sm, sd), D(ey, em, ed));
        Assert.Equal(years, service.Years);
        Assert.Equal(months, service.Months);
    }

    [Theory]
    [InlineData(0, 2, 0)]
    [InlineData(0, 3, 1)]
    [InlineData(0, 11, 1)]
    [InlineData(1, 0, 2)]
    [InlineData(2, 11, 2)]
    [InlineData(3, 0, 3)]
    [InlineData(5, 6, 5)]
    [InlineData(7, 11, 7)]
    [InlineData(8, 0, 8)]
    [InlineData(25, 0, 8)]
    public void Notice_follows_the_esa_schedule(int years, int months, int weeks) =>
        Assert.Equal(weeks, EmploymentCalculators.NoticeWeeks(new ServiceLength(years, months)));

    [Fact]
    public void Short_service_gets_notice_but_no_severance()
    {
        var result = EmploymentCalculators.Termination(D(2024, 3, 1), D(2026, 9, 15), 1_000m, Answer.Yes);

        Assert.Equal(2, result.NoticeWeeks);
        Assert.Equal(2_000m, result.TerminationPay);
        Assert.Equal(SeveranceStatus.UnderFiveYears, result.Severance);
        Assert.Equal(0m, result.SeveranceWeeks);
        Assert.Null(result.SeverancePay);
    }

    [Fact]
    public void Severance_counts_completed_months_as_a_fraction()
    {
        // 7 years 6 months with a payroll of $2.5 million or more: 7 weeks of notice and 7.5 weeks of severance.
        var result = EmploymentCalculators.Termination(D(2019, 1, 10), D(2026, 7, 10), 1_200m, Answer.Yes, D(2026, 5, 22));

        Assert.Equal(7, result.NoticeWeeks);
        Assert.Equal(0m, result.TerminationPay);   // 7 weeks of notice were given
        Assert.Equal(SeveranceStatus.Owed, result.Severance);
        Assert.Equal(7.5m, result.SeveranceWeeks);
        Assert.Equal(9_000m, result.SeverancePay);
    }

    [Fact]
    public void Severance_stops_at_26_weeks_and_notice_at_8()
    {
        var result = EmploymentCalculators.Termination(D(1990, 5, 1), D(2026, 5, 1), 900m, Answer.Yes);

        Assert.Equal(8, result.NoticeWeeks);
        Assert.Equal(26m, result.SeveranceWeeks);
        Assert.Equal(23_400m, result.SeverancePay);
    }

    [Theory]
    [InlineData(Answer.No, SeveranceStatus.PayrollUnder, 0)]
    [InlineData(Answer.NotSure, SeveranceStatus.OwedIfPayroll, 6)]
    public void Severance_depends_on_the_payroll(Answer payroll, SeveranceStatus status, int weeks)
    {
        var result = EmploymentCalculators.Termination(D(2020, 1, 1), D(2026, 1, 1), null, payroll, D(2025, 11, 1));

        Assert.Equal(status, result.Severance);
        Assert.Equal(weeks, result.SeveranceWeeks);
        Assert.Null(result.TerminationPay);
        Assert.Null(result.SeverancePay);
    }

    [Fact]
    public void Notice_weeks_count_employment_up_to_the_day_the_notice_is_given()
    {
        // O. Reg. 288/01, s. 8 (1): 2 years 11 months when the notice is given, 3 years on the last day: 2 weeks, not 3.
        var given = EmploymentCalculators.Termination(D(2023, 6, 1), D(2026, 6, 1), 1_000m, Answer.No, D(2026, 5, 18));
        Assert.Equal((2, 0m, 0m), (given.NoticeWeeks, given.MissingNoticeWeeks, given.TerminationPay));

        var none = EmploymentCalculators.Termination(D(2023, 6, 1), D(2026, 6, 1), 1_000m, Answer.No);
        Assert.Equal((3, 3m, 3_000m), (none.NoticeWeeks, none.MissingNoticeWeeks, none.TerminationPay));

        var tooShort = EmploymentCalculators.Termination(D(2023, 6, 1), D(2026, 6, 1), 1_000m, Answer.No, D(2026, 5, 25));
        Assert.True(tooShort.NoticeTooShort);
        Assert.Equal((2, 1m, 1_000m), (tooShort.NoticeWeeks, tooShort.MissingNoticeWeeks, tooShort.TerminationPay));
    }

    [Fact]
    public void Severance_counts_the_notice_that_was_not_given()
    {
        // Act, s. 65 (4): 7 years 6 months and no notice: 7 weeks more, so 7 years 7 months.
        var result = EmploymentCalculators.Termination(D(2019, 1, 10), D(2026, 7, 10), 1_200m, Answer.Yes);
        Assert.Equal(7.58m, result.SeveranceWeeks);

        // The missing weeks change the amount, not the 5 years needed (s. 64 (1)).
        Assert.Equal(SeveranceStatus.UnderFiveYears, EmploymentCalculators.Termination(D(2021, 7, 1), D(2026, 6, 15), null, Answer.Yes).Severance);
    }

    [Fact]
    public void A_notice_date_outside_the_employment_is_refused() =>
        Assert.Throws<ArgumentException>(() => EmploymentCalculators.Termination(D(2020, 5, 1), D(2026, 4, 1), null, Answer.Yes, D(2026, 4, 2)));

    [Fact]
    public void End_before_start_is_refused() =>
        Assert.Throws<ArgumentException>(() => EmploymentCalculators.Termination(D(2026, 5, 1), D(2026, 4, 1), null, Answer.Yes));

    [Theory]
    [InlineData(false, 2, 0.04, 2_000)]
    [InlineData(true, 3, 0.06, 3_000)]
    public void Vacation_is_4_or_6_percent(bool fiveYears, int weeks, double rate, double pay)
    {
        var result = EmploymentCalculators.Vacation(fiveYears, 50_000m);

        Assert.Equal(weeks, result.Weeks);
        Assert.Equal((decimal)rate, result.Rate);
        Assert.Equal((decimal)pay, result.Pay);
    }

    [Theory]
    [InlineData("1234", 1234)]
    [InlineData("1,234", 1234)]
    [InlineData("1,234.56", 1234.56)]
    [InlineData("$1,234,567.8", 1234567.8)]
    [InlineData("1 234,56", 1234.56)]
    [InlineData("1 234,56 $", 1234.56)]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("25,50", 25.50)]
    [InlineData("25.5", 25.5)]
    public void Reads_amounts_typed_in_english_or_french(string text, double expected) =>
        Assert.Equal((decimal)expected, EmploymentCalculators.ParseAmount(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-50")]
    [InlineData("1.2.3")]
    [InlineData("99999999")]
    public void Refuses_amounts_it_cannot_read(string? text) =>
        Assert.Null(EmploymentCalculators.ParseAmount(text));
}
