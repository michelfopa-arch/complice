using System.Globalization;
using System.Text;
using Complice.Core.Tools;

namespace Complice.Core.Hiring;

/// <summary>What the owner types in the job posting builder (roadmap #121). Pay: a minimum alone is a fixed pay.</summary>
public sealed record JobPostingInput
{
    public string Title { get; init; } = "";
    public string Duties { get; init; } = "";
    public string? Qualifications { get; init; }
    public decimal? PayMin { get; init; }
    public decimal? PayMax { get; init; }
    public PayPeriod PayPeriod { get; init; } = PayPeriod.Hour;
    /// <summary>For hourly pay only: the hours a week used to compare the range with the yearly limit.</summary>
    public decimal? HoursPerWeek { get; init; }
    public bool? ExistingVacancy { get; init; }
    public bool? UsesAi { get; init; }
    /// <summary>Employees on the day the posting goes up: every employee counts once, part-time and casual included.</summary>
    public int? EmployeeCount { get; init; }
}

/// <summary>Whether the rules apply, from the employee count the owner gave.</summary>
public enum PostingRulesApply { Unknown, Yes, No }

/// <summary>How one listed item stands in the posting being built. Never "complies": only included or not.</summary>
public enum PostingItemStatus { Included, NotNeeded, Missing, Warning }

/// <summary>
/// One item of the checklist. <see cref="Code"/>: pay, vacancy, ai, canadian_experience, interview_follow_up,
/// keep_copies. <see cref="Detail"/>: the amount or the sentence that triggered a warning, when there is one.
/// </summary>
public sealed record PostingItem(string Code, PostingItemStatus Status, string? Detail = null);

/// <summary>The pay as the owner entered it, with its yearly equivalent for the regulation's limits.</summary>
public sealed record PostingPay(decimal Low, decimal High, PayPeriod Period, decimal HoursPerWeek)
{
    public bool IsRange => High > Low;
    public decimal AnnualLow => JobPostingBuilder.Annual(Low, Period, HoursPerWeek);
    public decimal AnnualHigh => JobPostingBuilder.Annual(High, Period, HoursPerWeek);
    public decimal AnnualWidth => AnnualHigh - AnnualLow;
}

public sealed record PostingAssessment(
    PostingRulesApply RulesApply, PostingPay? Pay, IReadOnlyList<PostingItem> Items, IReadOnlyList<string> Errors)
{
    /// <summary>Items still to add or fix before the posting goes up.</summary>
    public int ToFix => Items.Count(i => i.Status is PostingItemStatus.Missing or PostingItemStatus.Warning);

    public bool RangeTooWide => Items.Any(i => i.Code == "pay" && i.Status == PostingItemStatus.Warning);
}

/// <summary>The words the builder adds to the posting, in one language.</summary>
public sealed record PostingTexts(string Language, string Text);

/// <summary>
/// The Ontario job posting builder (roadmap #121): from a short form, the items Ontario's Employment Standards Act,
/// 2000 (Part III.1, ss. 8.1 to 8.6, in force January 1, 2026) and O. Reg. 476/24 list for a publicly advertised job
/// posting, and the posting text with the statements included, in English and French.
/// <list type="bullet">
/// <item>Who: not an employer with fewer than 25 employees on the day the posting is posted (O. Reg. 476/24, s. 1).</item>
/// <item>Pay (ESA s. 8.2): expected pay or a range; a range no wider than the equivalent of $50,000 a year (reg. s. 4);
/// not required when the pay, or the top of the range, is the equivalent of more than $200,000 a year (reg. s. 3).</item>
/// <item>Canadian experience (s. 8.3): no requirement in the posting or its application form.</item>
/// <item>AI (s. 8.4): a statement when artificial intelligence screens, assesses or selects applicants.</item>
/// <item>Vacancy (s. 8.5): a statement saying whether the posting is for an existing vacancy.</item>
/// <item>After the interviews (s. 8.6, reg. s. 5): tell each interviewed applicant within 45 days whether a hiring
/// decision was made. Copies kept 3 years (s. 15 (7.1), (7.1.1)).</item>
/// </list>
/// It lists what may apply and what the text includes; it never says a posting complies.
/// </summary>
public static class JobPostingBuilder
{
    /// <summary>O. Reg. 476/24, s. 1: Part III.1 does not apply under this many employees on the posting day.</summary>
    public const int EmployeeThreshold = 25;
    /// <summary>O. Reg. 476/24, s. 4: a range may not exceed the equivalent of this amount a year.</summary>
    public const decimal MaxRangeWidth = 50_000m;
    /// <summary>O. Reg. 476/24, s. 3: above the equivalent of this amount a year, the pay need not be posted.</summary>
    public const decimal PayExemptAbove = 200_000m;
    /// <summary>O. Reg. 476/24, s. 5 (1): days after the last interview to tell the applicant.</summary>
    public const int FollowUpDays = 45;
    /// <summary>ESA s. 15 (7.1) and (7.1.1): years to keep each posting, its form and what applicants were told.</summary>
    public const int KeepYears = 3;
    /// <summary>The hours a week assumed for an hourly range when the owner gives none.</summary>
    public const decimal DefaultHoursPerWeek = 40m;

    public const int MaxTitle = 150;
    public const int MaxDuties = 4000;
    public const int MaxQualifications = 2000;
    public const decimal MaxPay = 10_000_000m;

    /// <summary>A yearly equivalent: hourly × hours a week × 52, monthly × 12. The regulation sets no method.</summary>
    public static decimal Annual(decimal amount, PayPeriod period, decimal hoursPerWeek) => period switch
    {
        PayPeriod.Hour => amount * hoursPerWeek * 52m,
        PayPeriod.Month => amount * 12m,
        _ => amount,
    };

    /// <summary>Whether Part III.1 may apply, from the employee count (O. Reg. 476/24, s. 1).</summary>
    public static PostingRulesApply RulesApply(int? employeeCount) => employeeCount switch
    {
        null => PostingRulesApply.Unknown,
        >= EmployeeThreshold => PostingRulesApply.Yes,
        _ => PostingRulesApply.No,
    };

    /// <summary>
    /// The low end of the business profile's headcount band ("n25_49" → 25, "n100_plus" → 100), or null. The bands
    /// never straddle 25, so the low end tells on which side of the threshold the business is.
    /// </summary>
    public static int? EmployeesFromBand(string? band)
    {
        if (band is null || !band.StartsWith('n')) return null;
        var end = band.IndexOf('_');
        return int.TryParse(end > 1 ? band[1..end] : band[1..], NumberStyles.None, CultureInfo.InvariantCulture, out var low) ? low : null;
    }

    /// <summary>True when a range is wider than the regulation's limit, once converted to a yearly amount.</summary>
    public static bool IsRangeTooWide(PostingPay pay) => pay.AnnualWidth > MaxRangeWidth;

    /// <summary>True when the pay, or the top of the range, is above $200,000 a year: the pay need not be posted.</summary>
    public static bool IsPayExempt(PostingPay pay) => pay.AnnualHigh > PayExemptAbove;

    public static PostingAssessment Assess(JobPostingInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(input.Title)) errors.Add("title_required");
        if (string.IsNullOrWhiteSpace(input.Duties)) errors.Add("duties_required");
        if (input.EmployeeCount is < 0) errors.Add("employees_invalid");

        var pay = PayOf(input, errors);
        var items = new List<PostingItem>
        {
            PayItem(pay),
            input.ExistingVacancy is null ? new("vacancy", PostingItemStatus.Missing) : new("vacancy", PostingItemStatus.Included),
            input.UsesAi switch
            {
                null => new("ai", PostingItemStatus.Missing),
                true => new("ai", PostingItemStatus.Included),
                false => new("ai", PostingItemStatus.NotNeeded),
            },
            CanadianExperienceItem(input),
            new("interview_follow_up", PostingItemStatus.NotNeeded),
            new("keep_copies", PostingItemStatus.NotNeeded),
        };
        return new PostingAssessment(RulesApply(input.EmployeeCount), pay, items, errors);
    }

    private static PostingPay? PayOf(JobPostingInput input, List<string> errors)
    {
        if (input.PayMin is null && input.PayMax is null) return null;
        var low = input.PayMin ?? input.PayMax!.Value;
        var high = input.PayMax ?? low;
        if (low <= 0 || high <= 0 || low > MaxPay || high > MaxPay)
        {
            errors.Add("pay_invalid");
            return null;
        }
        if (high < low)
        {
            errors.Add("pay_order");
            return null;
        }
        var hours = input.PayPeriod == PayPeriod.Hour ? input.HoursPerWeek ?? DefaultHoursPerWeek : DefaultHoursPerWeek;
        if (hours is <= 0 or > 80)
        {
            errors.Add("hours_invalid");
            hours = DefaultHoursPerWeek;
        }
        return new PostingPay(low, high, input.PayPeriod, hours);
    }

    private static PostingItem PayItem(PostingPay? pay)
    {
        if (pay is null) return new("pay", PostingItemStatus.Missing);
        if (IsPayExempt(pay)) return new("pay", PostingItemStatus.Included, "exempt");
        if (pay.IsRange && IsRangeTooWide(pay)) return new("pay", PostingItemStatus.Warning, "too_wide");
        return new("pay", PostingItemStatus.Included);
    }

    private static PostingItem CanadianExperienceItem(JobPostingInput input)
    {
        var text = $"{input.Title}\n{input.Duties}\n{input.Qualifications}";
        return JobPostingChecker.CanadianExperienceMention(text) is { } mention
            ? new("canadian_experience", PostingItemStatus.Warning, mention.Quote)
            : new("canadian_experience", PostingItemStatus.Included);
    }

    /// <summary>
    /// The posting text in "en" or "fr": the owner's title, duties and qualifications as typed, then the pay, the
    /// vacancy statement and the AI statement in the chosen language, for each answer the owner gave.
    /// </summary>
    public static string Compose(JobPostingInput input, string language)
    {
        ArgumentNullException.ThrowIfNull(input);
        var fr = language == "fr";
        var text = new StringBuilder();
        text.AppendLine(input.Title.Trim());
        text.AppendLine();
        text.AppendLine(Normalize(input.Duties));
        if (!string.IsNullOrWhiteSpace(input.Qualifications))
        {
            text.AppendLine();
            text.AppendLine(fr ? "Qualifications\u00A0:" : "Qualifications:");
            text.AppendLine(Normalize(input.Qualifications));
        }

        var statements = new List<string>();
        var errors = new List<string>();
        if (PayOf(input, errors) is { } pay) statements.Add(PayLine(pay, fr));
        if (input.ExistingVacancy is { } vacancy) statements.Add(VacancyLine(vacancy, fr));
        if (input.UsesAi == true) statements.Add(AiLine(fr));
        if (statements.Count > 0)
        {
            text.AppendLine();
            foreach (var statement in statements) text.AppendLine(statement);
        }
        return text.ToString().TrimEnd().Replace("\r\n", "\n");
    }

    public static string VacancyLine(bool existing, bool fr) => (existing, fr) switch
    {
        (true, false) => "This posting is for an existing vacancy.",
        (false, false) => "This posting is not for an existing vacancy.",
        (true, true) => "Cette offre vise un poste vacant existant.",
        (false, true) => "Cette offre ne vise pas un poste vacant existant.",
    };

    public static string AiLine(bool fr) => fr
        ? "Nous utilisons l'intelligence artificielle pour trier, évaluer ou choisir les candidatures à ce poste."
        : "We use artificial intelligence to screen, assess or select applicants for this position.";

    public static string PayLine(PostingPay pay, bool fr)
    {
        var per = (pay.Period, fr) switch
        {
            (PayPeriod.Hour, false) => "an hour",
            (PayPeriod.Month, false) => "a month",
            (_, false) => "a year",
            (PayPeriod.Hour, true) => "l'heure",
            (PayPeriod.Month, true) => "par mois",
            _ => "par année",
        };
        if (fr)
            return pay.IsRange
                ? $"Rémunération\u00A0: de {Money(pay.Low, true)} à {Money(pay.High, true)} {per}."
                : $"Rémunération\u00A0: {Money(pay.Low, true)} {per}.";
        return pay.IsRange
            ? $"Pay: {Money(pay.Low, false)} to {Money(pay.High, false)} {per}."
            : $"Pay: {Money(pay.Low, false)} {per}.";
    }

    /// <summary>"$55,000" or "$22.50"; in French "55 000 $" or "22,50 $" with non-breaking spaces.</summary>
    public static string Money(decimal amount, bool fr)
    {
        var whole = amount == decimal.Truncate(amount);
        var culture = CultureInfo.GetCultureInfo(fr ? "fr-CA" : "en-CA");
        var number = amount.ToString(whole ? "N0" : "N2", culture).Replace('\u202F', '\u00A0').Replace(' ', '\u00A0');
        return fr ? number + "\u00A0$" : "$" + number;
    }

    private static string Normalize(string? text) =>
        (text ?? "").Replace("\r\n", "\n").Trim();
}
