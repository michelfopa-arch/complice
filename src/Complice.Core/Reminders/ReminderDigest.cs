using Complice.Core.Rules;

namespace Complice.Core.Reminders;

/// <summary>A policy in force that some active employees have not signed.</summary>
public sealed record UnsignedPolicy(string TemplateCode, string TitleEn, string TitleFr, int Unsigned, int Employees)
{
    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
}

/// <summary>
/// What a business's weekly reminder says: reviews past due or coming up, rules that changed,
/// policies not signed by everyone, and how many obligations are still to do.
/// </summary>
public sealed record ReminderDigest(
    IReadOnlyList<Obligation> Overdue,
    IReadOnlyList<Obligation> Upcoming,
    IReadOnlyList<Obligation> Changed,
    IReadOnlyList<UnsignedPolicy> Unsigned,
    int MissingCount)
{
    /// <summary>Days ahead that a review counts as coming up.</summary>
    public const int UpcomingDays = 30;

    public bool IsEmpty => Overdue.Count == 0 && Upcoming.Count == 0 && Changed.Count == 0 && Unsigned.Count == 0 && MissingCount == 0;

    /// <summary>How many things the reminder lists (the missing obligations count as one).</summary>
    public int ItemCount => Overdue.Count + Upcoming.Count + Changed.Count + Unsigned.Count + (MissingCount > 0 ? 1 : 0);

    public static ReminderDigest Build(IReadOnlyList<Obligation> obligations, IEnumerable<UnsignedPolicy> policies, DateOnly today)
    {
        var horizon = today.AddDays(UpcomingDays).ToDateTime(TimeOnly.MinValue);
        var start = today.ToDateTime(TimeOnly.MinValue);
        return new ReminderDigest(
            obligations.Where(o => o.Status == ObligationStatus.ReviewDue).OrderBy(o => o.NextReviewOn).ToList(),
            obligations.Where(o => o.IsDone && o.NextReviewOn is { } next && next >= start && next <= horizon)
                .OrderBy(o => o.NextReviewOn).ToList(),
            obligations.Where(o => o.Status == ObligationStatus.Changed).ToList(),
            policies.Where(p => p.Unsigned > 0).ToList(),
            obligations.Count(o => o.Status == ObligationStatus.Missing));
    }
}
