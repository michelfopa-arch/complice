using Complice.Core.Rules;

namespace Complice.Core.Calendar;

public enum CalendarItemKind
{
    /// <summary>A review date that has passed.</summary>
    Overdue,
    /// <summary>A review coming up.</summary>
    Review,
    /// <summary>A rule that starts applying to the business on that day.</summary>
    NewRule,
    /// <summary>A rule that applies to the business and changes on that day.</summary>
    RuleChange,
}

public sealed record CalendarItem(DateOnly Date, CalendarItemKind Kind, string ObligationCode, string TitleEn, string TitleFr)
{
    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;

    /// <summary>Stays the same between two reads of the feed, so calendar apps update the event instead of adding one.</summary>
    public string Uid => $"{ObligationCode}-{Kind.ToString().ToLowerInvariant()}-{Date:yyyyMMdd}@complice";
}

/// <summary>A business's dates: past-due reviews, reviews coming up, and rules that start or change.</summary>
public sealed record ComplianceCalendar(IReadOnlyList<CalendarItem> Items, IReadOnlyList<Obligation> Missing, IReadOnlyList<Obligation> Changed)
{
    /// <summary>How far ahead reviews are listed.</summary>
    public const int ReviewMonthsAhead = 12;

    /// <summary>How far ahead new and changing rules are looked for.</summary>
    public const int RuleMonthsAhead = 24;

    public IEnumerable<CalendarItem> Overdue => Items.Where(i => i.Kind == CalendarItemKind.Overdue);
    public IEnumerable<CalendarItem> Upcoming => Items.Where(i => i.Kind != CalendarItemKind.Overdue);

    /// <summary>
    /// Builds the calendar from what applies today, the public list (start and next-version dates of every rule),
    /// and what applies on each of those future dates.
    /// </summary>
    public static ComplianceCalendar Build(
        DateOnly today,
        IReadOnlyList<Obligation> applyToday,
        IReadOnlyList<PublicObligation> allRules,
        IReadOnlyDictionary<DateOnly, IReadOnlyList<Obligation>> applyOnFutureDates)
    {
        var items = new List<CalendarItem>();
        var reviewHorizon = today.AddMonths(ReviewMonthsAhead);

        foreach (var obligation in applyToday)
        {
            if (obligation.NextReviewOn is not { } next) continue;
            var date = DateOnly.FromDateTime(next);
            if (obligation.Status == ObligationStatus.ReviewDue || date < today)
                items.Add(Item(date, CalendarItemKind.Overdue, obligation));
            else if (obligation.IsDone && date <= reviewHorizon)
                items.Add(Item(date, CalendarItemKind.Review, obligation));
        }

        var todayCodes = applyToday.Select(o => o.ObligationCode).ToHashSet();
        var rules = allRules.ToDictionary(r => r.ObligationCode);
        foreach (var (date, applying) in applyOnFutureDates)
        {
            foreach (var obligation in applying)
            {
                if (!rules.TryGetValue(obligation.ObligationCode, out var rule)) continue;
                if (!todayCodes.Contains(obligation.ObligationCode) && DateOnly.FromDateTime(rule.EffectiveFrom) == date)
                    items.Add(Item(date, CalendarItemKind.NewRule, obligation));
                else if (todayCodes.Contains(obligation.ObligationCode) && rule.NextVersionFrom is { } change && DateOnly.FromDateTime(change) == date)
                    items.Add(Item(date, CalendarItemKind.RuleChange, obligation));
            }
        }

        return new ComplianceCalendar(
            items.OrderBy(i => i.Date).ThenBy(i => i.Kind).ToList(),
            applyToday.Where(o => o.Status == ObligationStatus.Missing).ToList(),
            applyToday.Where(o => o.Status == ObligationStatus.Changed).ToList());
    }

    /// <summary>The future days on which a rule starts or changes, within <see cref="RuleMonthsAhead"/> months.</summary>
    public static IReadOnlyList<DateOnly> RuleDates(DateOnly today, IEnumerable<PublicObligation> allRules)
    {
        var horizon = today.AddMonths(RuleMonthsAhead);
        return allRules
            .SelectMany(r => new[] { (DateTime?)r.EffectiveFrom, r.NextVersionFrom })
            .Where(d => d is not null)
            .Select(d => DateOnly.FromDateTime(d!.Value))
            .Where(d => d > today && d <= horizon)
            .Distinct().Order().ToList();
    }

    private static CalendarItem Item(DateOnly date, CalendarItemKind kind, Obligation obligation) =>
        new(date, kind, obligation.ObligationCode, obligation.TitleEn, obligation.TitleFr);
}
