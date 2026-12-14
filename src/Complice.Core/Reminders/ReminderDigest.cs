using Complice.Core.Employees;
using Complice.Core.Rules;
using Complice.Core.Training;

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

/// <summary>A training with employees whose certificate expired, ends soon, or who never took it.</summary>
public sealed record TrainingAlert(string TrainingCode, string TitleEn, string TitleFr, int Expired, int Missing, int ExpiringSoon)
{
    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
}

/// <summary>A step still to do for a new employee: the poster to give, or the written job information.</summary>
public sealed record NewHireAlert(int EmployeeId, string FullName, string StepCode, DateOnly DueOn);

/// <summary>
/// What a business's weekly reminder says: reviews past due or coming up, rules that changed,
/// policies with a newer version, policies not signed by everyone, trainings to renew or take, and how many obligations are still to do.
/// </summary>
public sealed record ReminderDigest(
    IReadOnlyList<Obligation> Deadlines,
    IReadOnlyList<Obligation> Overdue,
    IReadOnlyList<Obligation> Upcoming,
    IReadOnlyList<Obligation> Changed,
    IReadOnlyList<OutdatedPolicy> Outdated,
    IReadOnlyList<UnsignedPolicy> Unsigned,
    int MissingCount)
{
    /// <summary>Days ahead that a review counts as coming up.</summary>
    public const int UpcomingDays = 30;

    /// <summary>Days ahead that a deadline is listed: a report or a filing takes longer to prepare than a review.</summary>
    public const int DeadlineDays = 60;

    /// <summary>Trainings that need attention (expired, missing, or ending within <see cref="TrainingStatus.SoonDays"/> days).</summary>
    public IReadOnlyList<TrainingAlert> Training { get; init; } = [];

    /// <summary>How many posters that apply are not recorded as up.</summary>
    public int PostersMissing { get; init; }

    /// <summary>New employees with something still to give them, soonest deadline first.</summary>
    public IReadOnlyList<NewHireAlert> NewHires { get; init; } = [];

    /// <summary>Open harassment complaint cases (roadmap #25): the reminder service keeps them for the owner's email only.</summary>
    public IReadOnlyList<Complice.Core.Complaints.ComplaintCase> Complaints { get; init; } = [];

    public bool IsEmpty => ItemCount == 0;

    /// <summary>How many things the reminder lists (the missing obligations count as one).</summary>
    public int ItemCount => Deadlines.Count + Overdue.Count + Upcoming.Count + Changed.Count + Outdated.Count + Unsigned.Count + Training.Count + NewHires.Count + (PostersMissing > 0 ? 1 : 0) + Complaints.Count + (MissingCount > 0 ? 1 : 0);

    /// <param name="outdated">Policies with a newer version. Their signatures are not chased: the new version needs new ones.</param>
    public static ReminderDigest Build(
        IReadOnlyList<Obligation> obligations, IEnumerable<UnsignedPolicy> policies, DateOnly today,
        IReadOnlyList<OutdatedPolicy>? outdated = null, IEnumerable<CourseStatus>? training = null, int postersMissing = 0,
        IEnumerable<NewHireStatus>? newHires = null)
    {
        outdated ??= [];
        var replaced = outdated.Select(p => p.TemplateCode).ToHashSet(StringComparer.Ordinal);
        var horizon = today.AddDays(UpcomingDays).ToDateTime(TimeOnly.MinValue);
        var start = today.ToDateTime(TimeOnly.MinValue);
        var deadlineHorizon = today.AddDays(DeadlineDays).ToDateTime(TimeOnly.MinValue);
        return new ReminderDigest(
            obligations.Where(o => o.DueOn is { } due && due <= deadlineHorizon).OrderBy(o => o.DueOn).ToList(),
            obligations.Where(o => o.Status == ObligationStatus.ReviewDue).OrderBy(o => o.NextReviewOn).ToList(),
            obligations.Where(o => o.IsDone && o.NextReviewOn is { } next && next >= start && next <= horizon)
                .OrderBy(o => o.NextReviewOn).ToList(),
            obligations.Where(o => o.Status == ObligationStatus.Changed).ToList(),
            outdated,
            policies.Where(p => p.Unsigned > 0 && !replaced.Contains(p.TemplateCode)).ToList(),
            obligations.Count(o => o.Status == ObligationStatus.Missing && !(o.DueOn is { } due && due <= deadlineHorizon)))
        {
            Training = (training ?? [])
                .Where(c => c.Expired + c.Missing + c.ExpiringSoon > 0)
                .Select(c => new TrainingAlert(c.Course.TrainingCode, c.Course.TitleEn, c.Course.TitleFr, c.Expired, c.Missing, c.ExpiringSoon))
                .ToList(),
            PostersMissing = postersMissing,
            NewHires = (newHires ?? [])
                .SelectMany(h => h.Open.Select(task => new NewHireAlert(h.Employee.EmployeeId, h.Employee.FullName, task.StepCode, task.DueOn)))
                .OrderBy(a => a.DueOn)
                .ToList(),
        };
    }
}

/// <summary>When a business gets its first weekly reminder.</summary>
public static class ReminderSchedule
{
    /// <summary>
    /// QA2-012: not on the day the business was set up, when the trial's welcome email already lists the first steps
    /// and the owner would get two or three emails at once. From the next day (dates as the business sees them).
    /// </summary>
    public static bool IsTooNew(DateOnly createdOn, DateOnly today) => createdOn >= today;
}
