using Complice.Core.Tools;

namespace Complice.Tests;

/// <summary>The free job posting checker reads English and French postings without a database.</summary>
public class JobPostingCheckerTests
{
    private const string GoodEnglish = """
        Line Cook - Bistro Lumière, Ottawa
        We are hiring a line cook to join our kitchen team. This posting is for an existing vacancy.
        Pay: $18.50 to $21.00 per hour, plus tips.
        We use artificial intelligence to screen applications; a person reviews every shortlisted candidate.
        Requirements: 2 years of experience in a busy kitchen, food handler certificate.
        """;

    private const string GoodFrench = """
        Cuisinier ou cuisinière - Bistro Lumière, Ottawa
        Nous embauchons pour un poste vacant dans notre cuisine.
        Salaire : 45 000 $ à 52 000 $ par année.
        Nous n'utilisons pas l'intelligence artificielle pour évaluer les candidatures.
        Exigences : deux ans d'expérience en restauration.
        """;

    private static PostingCheck Item(PostingReport report, string code) => report.Checks.Single(c => c.Code == code);

    [Fact]
    public void A_complete_english_posting_has_nothing_to_fix()
    {
        var report = JobPostingChecker.Check(GoodEnglish, Answer.Yes, Answer.Yes);

        Assert.Equal(0, report.ToFix);
        Assert.Equal(0, report.ToReview);
        Assert.Equal(18.50m, report.Pay!.Low);
        Assert.Equal(21.00m, report.Pay.High);
        Assert.Equal(PayPeriod.Hour, report.Pay.Period);
        Assert.False(report.Pay.PeriodGuessed);
        Assert.Contains("existing vacancy", Item(report, "vacancy").Quote);
        Assert.Contains("artificial intelligence", Item(report, "ai").Quote);
    }

    [Fact]
    public void A_complete_french_posting_has_nothing_to_fix()
    {
        var report = JobPostingChecker.Check(GoodFrench, Answer.Yes, Answer.No);

        Assert.Equal(0, report.ToFix);
        Assert.Equal(45_000m, report.Pay!.Low);
        Assert.Equal(52_000m, report.Pay.High);
        Assert.Equal(PayPeriod.Year, report.Pay.Period);
        Assert.Equal(CheckStatus.Ok, Item(report, "vacancy").Status);
        Assert.Equal(CheckStatus.Ok, Item(report, "ai").Status);
    }

    [Fact]
    public void A_bare_posting_misses_pay_vacancy_and_ai()
    {
        var report = JobPostingChecker.Check("Server wanted for a busy restaurant. Evenings and weekends. Apply in person.", Answer.Yes, Answer.Yes);

        Assert.Null(report.Pay);
        Assert.Equal(CheckStatus.Missing, Item(report, "pay").Status);
        Assert.Equal(CheckStatus.Missing, Item(report, "vacancy").Status);
        Assert.Equal(CheckStatus.Missing, Item(report, "ai").Status);
        Assert.Equal(CheckStatus.Ok, Item(report, "canadian_experience").Status);
        Assert.Equal(3, report.ToFix);
    }

    [Theory]
    [InlineData("Salary: $65,000 - $75,000 a year", 65_000, 75_000, PayPeriod.Year)]
    [InlineData("Salary range $65-75k annually", 65_000, 75_000, PayPeriod.Year)]
    [InlineData("Compensation: $80K to $120K per year", 80_000, 120_000, PayPeriod.Year)]
    [InlineData("Pay: $22/hr", 22, 22, PayPeriod.Hour)]
    [InlineData("Wage: $17.20 an hour", 17.20, 17.20, PayPeriod.Hour)]
    [InlineData("Salaire : entre 55 000 et 65 000 $ par année", 55_000, 65_000, PayPeriod.Year)]
    [InlineData("Taux horaire : 25,50 $ de l'heure", 25.50, 25.50, PayPeriod.Hour)]
    [InlineData("Rémunération : 4 500 $ par mois", 4_500, 4_500, PayPeriod.Month)]
    [InlineData("Salaire : 70 000 $", 70_000, 70_000, PayPeriod.Year)]
    public void Reads_pay_in_common_formats(string line, double low, double high, PayPeriod period)
    {
        var pay = JobPostingChecker.Check($"Join our team in Toronto. {line}. Apply today.", Answer.Yes, Answer.No).Pay;

        Assert.NotNull(pay);
        Assert.Equal((decimal)low, pay!.Low);
        Assert.Equal((decimal)high, pay.High);
        Assert.Equal(period, pay.Period);
    }

    [Fact]
    public void Prefers_the_amount_next_to_a_pay_word()
    {
        var pay = JobPostingChecker.Check("We raised $2,000,000 for charity last year. The salary is $58,000 per year.", Answer.Yes, Answer.No).Pay;
        Assert.Equal(58_000m, pay!.Low);
    }

    [Fact]
    public void Numbers_without_a_dollar_sign_are_not_pay()
    {
        var report = JobPostingChecker.Check("Open 7 days, 40 hours a week, 2 locations, call 613 555 0199, postal code K1A 0B1.", Answer.Yes, Answer.No);
        Assert.Null(report.Pay);
    }

    [Fact]
    public void A_yearly_range_wider_than_50000_is_a_problem()
    {
        var report = JobPostingChecker.Check("Salary: $60,000 - $120,000 per year. This is an existing vacancy.", Answer.Yes, Answer.No);

        Assert.Equal(CheckStatus.Problem, Item(report, "pay").Status);
        Assert.Equal(60_000m, report.Pay!.AnnualWidth);
    }

    [Fact]
    public void A_range_of_exactly_50000_is_fine()
    {
        var report = JobPostingChecker.Check("Salary: $80,000 - $130,000 per year.", Answer.Yes, Answer.No);
        Assert.Equal(CheckStatus.Ok, Item(report, "pay").Status);
    }

    [Fact]
    public void A_wide_hourly_range_is_only_flagged_for_review()
    {
        // $20 to $45 an hour is $52,000 wide at 40 hours a week: worth checking, not certain.
        var report = JobPostingChecker.Check("Pay: $20 - $45 per hour.", Answer.Yes, Answer.No);
        Assert.Equal(CheckStatus.Review, Item(report, "pay").Status);
    }

    [Fact]
    public void Pay_above_200000_is_not_required()
    {
        var report = JobPostingChecker.Check("Salary: $180,000 to $220,000 per year.", Answer.Yes, Answer.No);

        Assert.Equal(CheckStatus.NotRequired, Item(report, "pay").Status);
        Assert.True(report.PayExempt);
    }

    [Theory]
    [InlineData("Applicants must have Canadian work experience.")]
    [InlineData("Minimum 3 years of experience in Canada.")]
    [InlineData("Expérience canadienne requise.")]
    [InlineData("Au moins deux ans d'expérience de travail au Canada.")]
    public void Canadian_experience_requirements_are_a_problem(string line)
    {
        var report = JobPostingChecker.Check($"Office assistant. {line} Salary $45,000 per year.", Answer.Yes, Answer.No);

        var item = Item(report, "canadian_experience");
        Assert.Equal(CheckStatus.Problem, item.Status);
        Assert.Equal(line, item.Quote);
    }

    [Theory]
    [InlineData("Canadian experience is not required.")]
    [InlineData("L'expérience canadienne n'est pas exigée.")]
    public void Saying_canadian_experience_is_not_required_is_only_flagged_for_review(string line)
    {
        var report = JobPostingChecker.Check($"Office assistant. {line}", Answer.Yes, Answer.No);
        Assert.Equal(CheckStatus.Review, Item(report, "canadian_experience").Status);
    }

    [Fact]
    public void Ontario_experience_is_flagged_for_review()
    {
        var report = JobPostingChecker.Check("Bookkeeper. Two years of Ontario experience preferred.", Answer.Yes, Answer.No);
        Assert.Equal(CheckStatus.Review, Item(report, "canadian_experience").Status);
    }

    [Theory]
    [InlineData(Answer.Yes, CheckStatus.Missing)]
    [InlineData(Answer.No, CheckStatus.NotRequired)]
    [InlineData(Answer.NotSure, CheckStatus.Review)]
    public void Ai_statement_depends_on_whether_ai_is_used(Answer usesAi, CheckStatus expected)
    {
        var report = JobPostingChecker.Check("Cashier needed. Detailed training provided. Aide-caissier bienvenu.", Answer.Yes, usesAi);
        Assert.Equal(expected, Item(report, "ai").Status);
    }

    [Theory]
    [InlineData("We use AI tools to rank applications.")]
    [InlineData("Nous utilisons l'IA pour trier les candidatures.")]
    [InlineData("Applications are reviewed by an automated screening system.")]
    public void Finds_ai_statements(string line)
    {
        var report = JobPostingChecker.Check($"Cashier needed. {line}", Answer.Yes, Answer.Yes);
        Assert.Equal(CheckStatus.Ok, Item(report, "ai").Status);
    }

    [Theory]
    [InlineData("This is a current opening on our team.")]
    [InlineData("This posting is not for an existing vacancy; we are building a talent pool.")]
    [InlineData("Ce poste est actuellement vacant.")]
    [InlineData("Cette offre vise à constituer une banque de candidatures.")]
    public void Finds_vacancy_statements(string line)
    {
        var report = JobPostingChecker.Check($"Cashier needed. {line}", Answer.Yes, Answer.No);
        Assert.Equal(CheckStatus.Ok, Item(report, "vacancy").Status);
    }

    [Fact]
    public void Long_lines_are_quoted_around_the_match()
    {
        var filler = string.Join(' ', Enumerable.Repeat("We value teamwork and respect", 20));
        var report = JobPostingChecker.Check($"{filler} and Canadian experience is a must {filler}", Answer.Yes, Answer.No);

        var quote = Item(report, "canadian_experience").Quote!;
        Assert.Contains("Canadian experience", quote);
        Assert.True(quote.Length <= 202);
    }

    [Fact]
    public void Very_long_text_is_cut_not_refused()
    {
        var text = new string('a', JobPostingChecker.MaxLength + 5000) + " Canadian experience required.";
        var report = JobPostingChecker.Check(text, Answer.Yes, Answer.No);
        Assert.Equal(CheckStatus.Ok, Item(report, "canadian_experience").Status);
    }
}
