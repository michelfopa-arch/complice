using System.Globalization;
using System.Text.RegularExpressions;

namespace Complice.Core.Tools;

/// <summary>An owner's answer to a yes/no question where "not sure" is allowed.</summary>
public enum Answer { NotSure, Yes, No }

/// <summary>How one item of a job posting compares with the rule. Ordered from good to bad.</summary>
public enum CheckStatus { Ok, NotRequired, Review, Missing, Problem }

public enum PayPeriod { Hour, Month, Year }

/// <summary>The pay the checker read in the posting, so the owner can see what it understood.</summary>
public sealed record PayFound(string Text, decimal Low, decimal High, PayPeriod Period, bool PeriodGuessed)
{
    /// <summary>40 hours a week, 52 weeks: only used to compare an hourly range with the yearly limits.</summary>
    public const decimal HoursPerYear = 2080m;

    public bool IsRange => High > Low;
    public decimal AnnualLow => Annual(Low);
    public decimal AnnualHigh => Annual(High);
    public decimal AnnualWidth => AnnualHigh - AnnualLow;

    private decimal Annual(decimal amount) => Period switch
    {
        PayPeriod.Hour => amount * HoursPerYear,
        PayPeriod.Month => amount * 12,
        _ => amount,
    };
}

/// <summary>One item of the report. <see cref="Code"/> is pay, vacancy, ai or canadian_experience.</summary>
public sealed record PostingCheck(string Code, CheckStatus Status, string? Quote = null);

public sealed record PostingReport(Answer TwentyFiveOrMore, Answer UsesAi, PayFound? Pay, IReadOnlyList<PostingCheck> Checks)
{
    public int ToFix => Checks.Count(c => c.Status is CheckStatus.Missing or CheckStatus.Problem);
    public int ToReview => Checks.Count(c => c.Status == CheckStatus.Review);

    /// <summary>Pay above $200,000 a year: the pay rule does not apply.</summary>
    public bool PayExempt => Pay is { } pay && pay.AnnualHigh > JobPostingChecker.PayExemptAbove;
}

/// <summary>
/// Reads an Ontario job posting (English or French) against the public job posting rules in force
/// from January 1, 2026 (Employment Standards Act, 2000 and O. Reg. 476/24) for employers with 25 or more
/// employees: expected pay or a range of at most $50,000 (not required above $200,000), a statement on whether
/// the job is an existing vacancy, a statement when AI screens, assesses or selects applicants, and no
/// Canadian experience requirement. It looks for wording only; it never says a posting is compliant.
/// Nothing is stored: the text lives only for the request.
/// </summary>
public static class JobPostingChecker
{
    public const int MinLength = 40;
    public const int MaxLength = 20_000;
    public const decimal MaxRangeWidth = 50_000m;
    public const decimal PayExemptAbove = 200_000m;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);
    private const RegexOptions Words = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    // An amount: "$65,000", "$25.50", "65 000 $", "25,50 $", "$65k", "65K$", "70 000 dollars".
    private static readonly Regex Amount = new(
        @"(?<pre>\$\s?)?(?<int>\d{1,3}(?:[, ]\d{3})+|\d+)(?:[.,](?<dec>\d{1,2})(?!\d))?(?:\s?(?<k>[kK])(?![a-zA-Z]))?(?<post>\s?(?:\$|CAD\b|dollars\b))?",
        RegexOptions.CultureInvariant, Timeout);

    private static readonly Regex RangeJoin = new(@"^\s*(?:-|to|à|a|and|et|up\s+to|jusqu'à)\s*$", Words, Timeout);
    // The period must follow the amount directly: "$22/hr", "$65,000 a year", "25 $ de l'heure", "4 500 $ par mois".
    private const string PeriodLead = @"^[\s,.:()-]*(?:CAD\s+|dollars\s+)?(?:(?:per|an|a|par|de|each|every)\s+|/\s?)?(?:l'\s?)?";
    private static readonly Regex Hourly = new(PeriodLead + @"(?:hours?\b|hr\b|h\b|heure|hourly|horaire)", Words, Timeout);
    private static readonly Regex Monthly = new(PeriodLead + @"(?:months?\b|mois\b|monthly|mensuel)", Words, Timeout);
    private static readonly Regex Yearly = new(PeriodLead + @"(?:years?\b|yr\b|annum\b|annual|yearly|an\b|année|annuel)", Words, Timeout);
    private static readonly Regex PayWords = new(
        @"salary|\bpay\b|wage|compensation|\brate\b|earn|salaire|rémunération|\btaux\b|traitement|gagner",
        Words, Timeout);

    private static readonly Regex Vacancy = new(
        @"\b(?:existing|current|actual)\s+(?:vacanc|opening|position|role|job)|\bvacant\s+(?:position|role|job)|\bposition\s+is\s+(?:currently\s+)?vacant" +
        @"|\bvacanc(?:y|ies)\b|\bfuture\s+(?:vacanc|opening|opportunit|need|position)|\btalent\s+(?:pool|pipeline|community)|\bevergreen\b" +
        @"|\bposte\s+(?:est\s+)?(?:actuellement\s+|présentement\s+)?vacant|\bvacance\s+(?:existante|actuelle)|\bposte\s+existant|\bbanque\s+de\s+candidat" +
        @"|\bbassin\s+de\s+candidat|\bréserve\s+de\s+candidat|\bcandidatures\s+futures|\bbesoins\s+futurs|\bpostes?\s+futurs?",
        Words, Timeout);

    private static readonly Regex AiWords = new(
        @"artificial\s+intelligence|automated\s+(?:screening|tool|system|assessment|decision|ranking)|machine\s+learning|algorithm" +
        @"|intelligence\s+artificielle|outils?\s+automatisés?|(?:tri|évaluation|sélection)\s+automatisée?|apprentissage\s+automatique|algorithme",
        Words, Timeout);

    // "AI" and "IA" only in capitals, so that words such as "aide" or "detail" never count.
    private static readonly Regex AiShort = new(@"(?<![\p{L}\d])(?:A\.?I\.?|I\.?A\.?)(?![\p{L}\d])", RegexOptions.CultureInvariant, Timeout);

    private static readonly Regex CanadianExperience = new(
        @"canadian\s+(?:work\s+|job\s+|professional\s+|employment\s+)?experience|experience\s+(?:working\s+)?in\s+canada|canadian\s+work\s+history" +
        @"|expérience\s+(?:de\s+travail\s+|professionnelle\s+)?(?:canadienne|au\s+canada)",
        Words, Timeout);

    private static readonly Regex LocalExperience = new(
        @"north\s+american\s+experience|(?:ontario|québec|quebec)\s+(?:work\s+)?experience|experience\s+in\s+(?:ontario|québec|quebec)" +
        @"|expérience\s+(?:nord-américaine|en\s+ontario|au\s+québec|ontarienne|québécoise)",
        Words, Timeout);

    private static readonly Regex NotRequired = new(
        @"not\s+(?:required|necessary|needed|mandatory)|no\s+canadian|n'est\s+pas\s+(?:requise|exigée|nécessaire|obligatoire)|pas\s+(?:requise|exigée|nécessaire|obligatoire)|aucune\s+expérience",
        Words, Timeout);

    public static PostingReport Check(string text, Answer twentyFiveOrMore, Answer usesAi)
    {
        ArgumentNullException.ThrowIfNull(text);
        var posting = Normalize(text.Length > MaxLength ? text[..MaxLength] : text);

        var pay = FindPay(posting);
        var checks = new List<PostingCheck>
        {
            CheckPay(pay),
            Find(posting, Vacancy) is { } vacancy ? new("vacancy", CheckStatus.Ok, vacancy) : new("vacancy", CheckStatus.Missing),
            CheckAi(posting, usesAi),
            CheckCanadianExperience(posting),
        };
        return new PostingReport(twentyFiveOrMore, usesAi, pay, checks);
    }

    private static PostingCheck CheckPay(PayFound? pay)
    {
        if (pay is null) return new("pay", CheckStatus.Missing);
        if (pay.AnnualHigh > PayExemptAbove) return new("pay", CheckStatus.NotRequired, pay.Text);
        if (pay.AnnualWidth > MaxRangeWidth)
        {
            // A yearly range is clearly too wide; an hourly or monthly one only once converted with our assumption.
            return new("pay", pay.Period == PayPeriod.Year && !pay.PeriodGuessed ? CheckStatus.Problem : CheckStatus.Review, pay.Text);
        }
        return new("pay", CheckStatus.Ok, pay.Text);
    }

    private static PostingCheck CheckAi(string posting, Answer usesAi)
    {
        var quote = Find(posting, AiWords) ?? Find(posting, AiShort);
        if (quote is not null) return new("ai", CheckStatus.Ok, quote);
        return usesAi switch
        {
            Answer.Yes => new("ai", CheckStatus.Missing),
            Answer.No => new("ai", CheckStatus.NotRequired),
            _ => new("ai", CheckStatus.Review),
        };
    }

    /// <summary>
    /// The sentence of a text that names Canadian (or Ontario, North American) experience, with how it reads:
    /// <see cref="CheckStatus.Problem"/> as a requirement, <see cref="CheckStatus.Review"/> when unclear;
    /// null when the text names none (or says it is not required). Used by the job posting builder (roadmap #121).
    /// </summary>
    public static PostingCheck? CanadianExperienceMention(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var check = CheckCanadianExperience(Normalize(text.Length > MaxLength ? text[..MaxLength] : text));
        return check.Status == CheckStatus.Ok ? null : check;
    }

    private static PostingCheck CheckCanadianExperience(string posting)
    {
        if (Find(posting, CanadianExperience) is { } quote)
            return new("canadian_experience", NotRequired.IsMatch(quote) ? CheckStatus.Review : CheckStatus.Problem, quote);
        if (Find(posting, LocalExperience) is { } local)
            return new("canadian_experience", NotRequired.IsMatch(local) ? CheckStatus.Ok : CheckStatus.Review, local);
        return new("canadian_experience", CheckStatus.Ok);
    }

    /// <summary>The sentence holding the first match, or null.</summary>
    private static string? Find(string posting, Regex pattern)
    {
        var match = pattern.Match(posting);
        return match.Success ? Sentence(posting, match.Index, match.Length) : null;
    }

    private static string Sentence(string posting, int index, int length)
    {
        var start = index;
        while (start > 0 && !IsSentenceEnd(posting, start - 1)) start--;
        var end = index + length;
        while (end < posting.Length && !IsSentenceEnd(posting, end)) end++;
        if (end < posting.Length && posting[end] is '.' or '!' or '?') end++;

        var sentence = posting[start..end].Trim();
        if (sentence.Length <= 200) return sentence;

        // A long line: keep 200 characters around the match.
        var from = Math.Clamp(index - start - 80, 0, sentence.Length - 200);
        return (from > 0 ? "…" : "") + sentence.Substring(from, 200).Trim() + (from + 200 < sentence.Length ? "…" : "");
    }

    private static bool IsSentenceEnd(string text, int i) =>
        text[i] == '\n' || (text[i] is '.' or '!' or '?' && (i + 1 >= text.Length || char.IsWhiteSpace(text[i + 1])));

    private static string Normalize(string text) => text
        .Replace(' ', ' ').Replace(' ', ' ').Replace(' ', ' ')
        .Replace('’', '\'').Replace('–', '-').Replace('—', '-').Replace('‒', '-')
        .Replace("\r\n", "\n").Replace('\t', ' ');

    private sealed record Money(int Index, int End, decimal Value, bool HasK, bool HasCurrency);

    /// <summary>The posting's pay: a range or a single amount with a dollar sign, preferring one near a pay word.</summary>
    internal static PayFound? FindPay(string posting)
    {
        var amounts = new List<Money>();
        foreach (Match m in Amount.Matches(posting))
        {
            // Skip digits glued to letters or other digits ("401k", "A1B 2C3", phone numbers keep their own shape).
            if (m.Index > 0 && char.IsLetterOrDigit(posting[m.Index - 1]) && !m.Groups["pre"].Success) continue;
            var whole = decimal.Parse(m.Groups["int"].Value.Replace(",", "").Replace(" ", ""), CultureInfo.InvariantCulture);
            if (m.Groups["dec"].Success) whole += decimal.Parse("0." + m.Groups["dec"].Value, CultureInfo.InvariantCulture);
            var hasK = m.Groups["k"].Success;
            amounts.Add(new Money(m.Index, m.Index + m.Length, hasK ? whole * 1000 : whole, hasK,
                m.Groups["pre"].Success || m.Groups["post"].Success));
        }

        var candidates = new List<(int Index, int End, decimal Low, decimal High)>();
        for (var i = 0; i < amounts.Count; i++)
        {
            var a = amounts[i];
            if (i + 1 < amounts.Count && RangeJoin.IsMatch(posting[a.End..amounts[i + 1].Index]))
            {
                var b = amounts[i + 1];
                if (a.HasCurrency || b.HasCurrency)
                {
                    var low = a.Value;
                    if (b.HasK && !a.HasK && low < 1000) low *= 1000;   // "65-75k"
                    if (low > 0 && b.Value >= low)
                    {
                        candidates.Add((a.Index, b.End, low, b.Value));
                        i++;
                        continue;
                    }
                }
            }
            if (a.HasCurrency && a.Value > 0) candidates.Add((a.Index, a.End, a.Value, a.Value));
        }
        if (candidates.Count == 0) return null;

        var chosen = candidates.FirstOrDefault(c => PayWords.IsMatch(Before(posting, c.Index)) || PeriodOf(posting, c.End) is not null);
        if (chosen == default) chosen = candidates[0];

        var period = PeriodOf(posting, chosen.End);
        var guessed = period is null;
        return new PayFound(posting[chosen.Index..chosen.End].Trim(), chosen.Low, chosen.High,
            period ?? (chosen.High < 200 ? PayPeriod.Hour : PayPeriod.Year), guessed);
    }

    /// <summary>The words just before an amount, within its line: "Salary: ", "Taux horaire : ".</summary>
    private static string Before(string posting, int index)
    {
        var before = posting[Math.Max(0, index - 40)..index];
        var cut = before.LastIndexOf('\n');
        return cut >= 0 ? before[(cut + 1)..] : before;
    }

    /// <summary>The pay period written right after an amount: "/h", "per hour", "par année", "a year".</summary>
    private static PayPeriod? PeriodOf(string posting, int end)
    {
        var after = posting[end..Math.Min(posting.Length, end + 25)];
        if (Hourly.IsMatch(after)) return PayPeriod.Hour;
        if (Monthly.IsMatch(after)) return PayPeriod.Month;
        if (Yearly.IsMatch(after)) return PayPeriod.Year;
        return null;
    }
}
