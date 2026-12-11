using Complice.Core.Rules;
using Complice.Core.Training;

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
    /// <summary>The deadline of an obligation not done yet.</summary>
    Deadline,
    /// <summary>A deadline that has passed with the obligation still not done.</summary>
    DeadlinePassed,
    /// <summary>An employee's training certificate ends on that day.</summary>
    TrainingExpires,
    /// <summary>An employee's training certificate has ended and was not renewed.</summary>
    TrainingExpired,
}

/// <param name="Key">Makes the event unique when one obligation has several on a day (one per employee for a training).</param>
public sealed record CalendarItem(DateOnly Date, CalendarItemKind Kind, string ObligationCode, string TitleEn, string TitleFr, string? Key = null)
{
    public bool IsTraining => Kind is CalendarItemKind.TrainingExpires or CalendarItemKind.TrainingExpired;

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;

    /// <summary>Stays the same between two reads of the feed, so calendar apps update the event instead of adding one.</summary>
    public string Uid => $"{Key ?? ObligationCode}-{Kind.ToString().ToLowerInvariant()}-{Date:yyyyMMdd}@complice";
}

/// <summary>A business's dates: past-due reviews, reviews coming up, and rules that start or change.</summary>
public sealed record ComplianceCalendar(IReadOnlyList<CalendarItem> Items, IReadOnlyList<Obligation> Missing, IReadOnlyList<Obligation> Changed)
{
    /// <summary>How far ahead reviews are listed.</summary>
    public const int ReviewMonthsAhead = 12;

    /// <summary>How far ahead new and changing rules are looked for.</summary>
    public const int RuleMonthsAhead = 24;

    public IEnumerable<CalendarItem> Overdue => Items.Where(IsPast);
    public IEnumerable<CalendarItem> Upcoming => Items.Where(i => !IsPast(i));

    private static bool IsPast(CalendarItem item) => item.Kind is CalendarItemKind.Overdue or CalendarItemKind.DeadlinePassed or CalendarItemKind.TrainingExpired;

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
            if (obligation.DueOn is { } due)
            {
                var dueOn = DateOnly.FromDateTime(due);
                items.Add(Item(dueOn, dueOn < today ? CalendarItemKind.DeadlinePassed : CalendarItemKind.Deadline, obligation));
            }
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

    /// <summary>
    /// Adds the end of each employee's latest training certificate: those already ended (not renewed) and those ending
    /// within <see cref="ReviewMonthsAhead"/> months.
    /// </summary>
    public ComplianceCalendar WithTraining(DateOnly today, IEnumerable<CourseStatus> courses)
    {
        var horizon = today.AddMonths(ReviewMonthsAhead);
        var added = courses
            .SelectMany(c => c.Rows)
            .Where(r => r.Latest?.ExpiresOn is not null)
            .Select(r => (Row: r, Date: DateOnly.FromDateTime(r.Latest!.ExpiresOn!.Value)))
            .Where(x => x.Date <= horizon)
            .Select(x => new CalendarItem(x.Date,
                x.Row.State == TrainingState.Expired ? CalendarItemKind.TrainingExpired : CalendarItemKind.TrainingExpires,
                x.Row.Course.ObligationCode,
                $"{x.Row.Course.TitleEn} — {x.Row.FullName}",
                $"{x.Row.Course.TitleFr} — {x.Row.FullName}",
                $"{x.Row.Course.TrainingCode}-{x.Row.EmployeeId}"));
        return this with { Items = Items.Concat(added).OrderBy(i => i.Date).ThenBy(i => i.Kind).ToList() };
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
