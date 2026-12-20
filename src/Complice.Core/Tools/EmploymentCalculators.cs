using System.Globalization;

namespace Complice.Core.Tools;

/// <summary>Completed years and months of employment between two dates, as the notice and severance rules count them.</summary>
public sealed record ServiceLength(int Years, int Months)
{
    public int TotalMonths => Years * 12 + Months;

    /// <summary>Years with the completed months as a fraction: 7 years 6 months = 7.5.</summary>
    public decimal AsYears => Years + Months / 12m;

    public static ServiceLength Between(DateOnly start, DateOnly end)
    {
        var months = (end.Year - start.Year) * 12 + end.Month - start.Month;
        // A month is complete on the same day of the month, or on the last day of a shorter month (Jan 31 → Feb 28).
        var monthComplete = end.Day >= start.Day || end.Day == DateTime.DaysInMonth(end.Year, end.Month);
        if (!monthComplete) months--;
        months = Math.Max(0, months);
        return new ServiceLength(months / 12, months % 12);
    }
}

public enum SeveranceStatus
{
    /// <summary>Fewer than 5 years of employment.</summary>
    UnderFiveYears,
    /// <summary>5 years or more, but the employer's payroll is under $2.5 million.</summary>
    PayrollUnder,
    /// <summary>5 years or more and a payroll of $2.5 million or more.</summary>
    Owed,
    /// <summary>5 years or more; owed only if the payroll is $2.5 million or more.</summary>
    OwedIfPayroll,
}

public sealed record TerminationResult(
    ServiceLength Service, int NoticeWeeks, decimal? TerminationPay,
    SeveranceStatus Severance, decimal SeveranceWeeks, decimal? SeverancePay,
    decimal MissingNoticeWeeks = 0)
{
    /// <summary>Part of the notice was given, but not all of it.</summary>
    public bool NoticeTooShort => MissingNoticeWeeks > 0 && MissingNoticeWeeks < NoticeWeeks;

    public bool SeveranceMayApply => Severance is SeveranceStatus.Owed or SeveranceStatus.OwedIfPayroll;
}

public sealed record VacationResult(bool FiveYearsOrMore, int Weeks, decimal Rate, decimal? Pay);

/// <summary>
/// Ontario Employment Standards Act, 2000 minimums for an individual termination (not a mass termination of 50 or more
/// employees) and for vacation. Information only: contracts, policies and exemptions can change the result.
/// </summary>
public static class EmploymentCalculators
{
    public const int MaxNoticeWeeks = 8;
    public const decimal MaxSeveranceWeeks = 26m;
    public const int SeveranceMinYears = 5;
    public const decimal SeverancePayroll = 2_500_000m;

    /// <summary>
    /// Notice (or pay instead of notice): none under 3 months; 1 week under 1 year; 2 weeks from 1 to under 3 years;
    /// then 1 week per completed year, up to 8 weeks at 8 years or more.
    /// </summary>
    public static int NoticeWeeks(ServiceLength service) => service switch
    {
        { TotalMonths: < 3 } => 0,
        { Years: < 1 } => 1,
        { Years: < 3 } => 2,
        _ => Math.Min(MaxNoticeWeeks, service.Years),
    };

    /// <summary>
    /// Severance pay: with 5 years or more and a payroll of $2.5 million or more, one week of regular wages per completed
    /// year plus completed months as a fraction of a year, up to 26 weeks.
    /// The notice weeks count employment up to the day the written notice is given, or to the last day without notice
    /// (O. Reg. 288/01, s. 8 (1)). Severance pay is counted as if the missing notice had been worked (Act, s. 65 (4)).
    /// </summary>
    /// <param name="noticeGiven">The day the written notice was given; null when the employer pays instead of notice.</param>
    public static TerminationResult Termination(DateOnly start, DateOnly end, decimal? weeklyWages, Answer payrollAtLeast25M, DateOnly? noticeGiven = null)
    {
        if (end < start) throw new ArgumentException("The end date is before the start date.", nameof(end));
        if (noticeGiven < start || noticeGiven > end) throw new ArgumentException("The notice date is outside the employment.", nameof(noticeGiven));

        var service = ServiceLength.Between(start, end);
        var notice = NoticeWeeks(ServiceLength.Between(start, noticeGiven ?? end));
        var missingDays = Math.Max(0, notice * 7 - (end.DayNumber - (noticeGiven ?? end).DayNumber));
        var missingWeeks = Math.Round(missingDays / 7m, 2);
        var severanceWeeks = Math.Min(MaxSeveranceWeeks, Math.Round(ServiceLength.Between(start, end.AddDays(missingDays)).AsYears, 2));
        var status = service.Years < SeveranceMinYears ? SeveranceStatus.UnderFiveYears : payrollAtLeast25M switch
        {
            Answer.Yes => SeveranceStatus.Owed,
            Answer.No => SeveranceStatus.PayrollUnder,
            _ => SeveranceStatus.OwedIfPayroll,
        };
        if (status is SeveranceStatus.UnderFiveYears or SeveranceStatus.PayrollUnder) severanceWeeks = 0;

        decimal? terminationPay = weeklyWages is { } wages ? Math.Round(wages * missingDays / 7m, 2) : null;
        decimal? severancePay = weeklyWages is { } weekly && severanceWeeks > 0 ? Math.Round(weekly * severanceWeeks, 2) : null;
        return new TerminationResult(service, notice, terminationPay, status, severanceWeeks, severancePay, missingWeeks);
    }

    /// <summary>
    /// Vacation: 2 weeks and 4% of gross wages (vacation pay excluded) under 5 years; 3 weeks and 6% from 5 years.
    /// </summary>
    public static VacationResult Vacation(bool fiveYearsOrMore, decimal? grossWages)
    {
        var rate = fiveYearsOrMore ? 0.06m : 0.04m;
        return new VacationResult(fiveYearsOrMore, fiveYearsOrMore ? 3 : 2, rate, grossWages is { } wages ? Math.Round(wages * rate, 2) : null);
    }

    /// <summary>
    /// Reads an amount typed the English or the French way: "1,234.56", "1 234,56", "$1234", "1234,5 $".
    /// Null when empty, unreadable, negative or above $10 million.
    /// </summary>
    public static decimal? ParseAmount(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var s = new string(text.Where(c => !char.IsWhiteSpace(c) && c is not '$' and not ' ' and not ' ').ToArray());
        if (s.Length == 0 || s.Any(c => !char.IsDigit(c) && c is not ',' and not '.')) return null;

        var lastComma = s.LastIndexOf(',');
        var lastDot = s.LastIndexOf('.');
        if (lastComma >= 0 && lastDot >= 0)
        {
            // Both: the last one is the decimal mark.
            var decimalMark = lastComma > lastDot ? ',' : '.';
            s = s.Replace(decimalMark == ',' ? "." : ",", "").Replace(',', '.');
        }
        else if (lastComma >= 0)
        {
            // Only commas: "25,50" is a decimal; "1,234" or "1,234,567" groups thousands.
            var decimals = s.Length - lastComma - 1;
            s = s.Count(c => c == ',') == 1 && decimals is 1 or 2 ? s.Replace(',', '.') : s.Replace(",", "");
        }

        if (s.Count(c => c == '.') > 1) return null;
        return decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) && value <= 10_000_000m
            ? value
            : null;
    }
}
