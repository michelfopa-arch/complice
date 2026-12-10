using Complice.Core.Rules;

namespace Complice.Core.Reminders;

/// <summary>A policy in force that some active employees have not signed.</summary>
public sealed record UnsignedPolicy(string TemplateCode, string TitleEn, string TitleFr, int Unsigned, int Employees)
{
    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
}

/// <summary>A policy in force whose template has a newer version, usually after a law change.</summary>
public sealed record OutdatedPolicy(string TemplateCode, string TitleEn, string TitleFr, string VersionLabel)
{
    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
}

/// <summary>
/// What a business's weekly reminder says: reviews past due or coming up, rules that changed,
/// policies with a newer version, policies not signed by everyone, and how many obligations are still to do.
/// </summary>
public sealed record ReminderDigest(
    IReadOnlyList<Obligation> Overdue,
    IReadOnlyList<Obligation> Upcoming,
    IReadOnlyList<Obligation> Changed,
    IReadOnlyList<OutdatedPolicy> Outdated,
    IReadOnlyList<UnsignedPolicy> Unsigned,
    int MissingCount)
{
    /// <summary>Days ahead that a review counts as coming up.</summary>
    public const int UpcomingDays = 30;

    public bool IsEmpty => ItemCount == 0;

    /// <summary>How many things the reminder lists (the missing obligations count as one).</summary>
    public int ItemCount => Overdue.Count + Upcoming.Count + Changed.Count + Outdated.Count + Unsigned.Count + (MissingCount > 0 ? 1 : 0);

    /// <param name="outdated">Policies with a newer version. Their signatures are not chased: the new version needs new ones.</param>
    public static ReminderDigest Build(
        IReadOnlyList<Obligation> obligations, IEnumerable<UnsignedPolicy> policies, DateOnly today,
        IReadOnlyList<OutdatedPolicy>? outdated = null)
    {
        outdated ??= [];
        var replaced = outdated.Select(p => p.TemplateCode).ToHashSet(StringComparer.Ordinal);
        var horizon = today.AddDays(UpcomingDays).ToDateTime(TimeOnly.MinValue);
        var start = today.ToDateTime(TimeOnly.MinValue);
        return new ReminderDigest(
            obligations.Where(o => o.Status == ObligationStatus.ReviewDue).OrderBy(o => o.NextReviewOn).ToList(),
            obligations.Where(o => o.IsDone && o.NextReviewOn is { } next && next >= start && next <= horizon)
                .OrderBy(o => o.NextReviewOn).ToList(),
            obligations.Where(o => o.Status == ObligationStatus.Changed).ToList(),
            outdated,
            policies.Where(p => p.Unsigned > 0 && !replaced.Contains(p.TemplateCode)).ToList(),
            obligations.Count(o => o.Status == ObligationStatus.Missing));
    }
}
