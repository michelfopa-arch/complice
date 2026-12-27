using Complice.Core.Employees;
using Complice.Core.Rules;
using Complice.Core.Training;

namespace Complice.Core.Reminders;

/// <summary>
/// An active employee with policies in force still to sign (roadmap #87, slice G: the weekly email groups by person).
/// <paramref name="LinkSentUtc"/>: when a link was last emailed at the owner's request; <paramref name="RemindedUtc"/>:
/// the last automatic reminder since.
/// </summary>
public sealed record UnsignedPerson(int EmployeeId, string FullName, IReadOnlyList<int> AdoptedPolicyIds, DateTime? LinkSentUtc = null, DateTime? RemindedUtc = null)
{
    public int Policies => AdoptedPolicyIds.Count;
}

/// <summary>A policy in force whose template has a newer version, usually after a law change.
/// <paramref name="AdoptedPolicyId"/>: the adoption in force, whose signatures are no longer chased.</summary>
public sealed record OutdatedPolicy(string TemplateCode, string TitleEn, string TitleFr, string VersionLabel, int? AdoptedPolicyId = null)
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
    IReadOnlyList<UnsignedPerson> UnsignedPeople,
    int MissingCount)
{
    /// <summary>People named in the email; the rest are counted ("and 4 more") and seen on "Signatures by person".</summary>
    public const int PeopleShown = 10;

    /// <summary>The people named in the email, at most <see cref="PeopleShown"/>.</summary>
    public IReadOnlyList<UnsignedPerson> PeopleNamed => UnsignedPeople.Take(PeopleShown).ToList();

    /// <summary>How many more people have something to sign ("and 4 more").</summary>
    public int PeopleNotNamed => Math.Max(0, UnsignedPeople.Count - PeopleShown);

    /// <summary>Days ahead that a review counts as coming up.</summary>
    public const int UpcomingDays = 30;

    /// <summary>Days ahead that a deadline is listed: a report or a filing takes longer to prepare than a review.</summary>
    public const int DeadlineDays = 60;

    /// <summary>Trainings that need attention (expired, missing, or ending within <see cref="TrainingStatus.SoonDays"/> days).</summary>
    public IReadOnlyList<TrainingAlert> Training { get; init; } = [];

    /// <summary>How many posters that apply are not recorded as up.</summary>
    public int PostersMissing { get; init; }

    /// <summary>QA pre-pilot m-06: subcontractor documents expired or ending within 30 days (as the dashboard counts them).</summary>
    public IReadOnlyList<Complice.Core.Subcontractors.SubcontractorExpiry> SubcontractorDocs { get; init; } = [];

    /// <summary>New employees with something still to give them, soonest deadline first.</summary>
    public IReadOnlyList<NewHireAlert> NewHires { get; init; } = [];

    /// <summary>Open harassment complaint cases (roadmap #25): the reminder service keeps them for the owner's email only.</summary>
    public IReadOnlyList<Complice.Core.Complaints.ComplaintCase> Complaints { get; init; } = [];

    /// <summary>Requests about personal information not answered yet (roadmap #92, Québec), for the owner's email only. All
    /// the open ones: the email is weekly and a request has 30 days, so each is listed before its last day.</summary>
    public IReadOnlyList<Complice.Core.Privacy.PrivacyRequest> PrivacyRequests { get; init; } = [];

    /// <summary>What someone with this role may read: complaints and requests about personal information are the owner's.</summary>
    public ReminderDigest ForRole(string role) =>
        role == Complice.Core.Auth.UserRoles.Owner ? this : this with { Complaints = [], PrivacyRequests = [] };

    /// <summary>
    /// Roadmap #108: the business's own policies whose review, as the owner chose it when saving them, is due or comes
    /// within <see cref="UpcomingDays"/> days. The owner's own reminder, not a legal requirement.
    /// </summary>
    public IReadOnlyList<Complice.Core.Policies.OwnPolicySummary> OwnReviews { get; init; } = [];

    /// <summary>The own policies to review (roadmap #108), soonest first.</summary>
    public static IReadOnlyList<Complice.Core.Policies.OwnPolicySummary> OwnReviewsOf(IEnumerable<Complice.Core.Policies.OwnPolicySummary> own, DateOnly today) =>
        own.Where(p => p.IsReviewSoon(today, UpcomingDays)).OrderBy(p => p.NextReviewOn).ToList();

    public bool IsEmpty => ItemCount == 0;

    /// <summary>How many things the reminder lists (the missing obligations count as one).</summary>
    public int ItemCount => Deadlines.Count + Overdue.Count + Upcoming.Count + Changed.Count + Outdated.Count + UnsignedPeople.Count + Training.Count + NewHires.Count + (PostersMissing > 0 ? 1 : 0) + SubcontractorDocs.Count + Complaints.Count + PrivacyRequests.Count + OwnReviews.Count + (MissingCount > 0 ? 1 : 0);

    /// <param name="people">Who has policies to sign (tenant.PendingSignature_ByPerson), in the order to list them.</param>
    /// <param name="outdated">Policies with a newer version. Their signatures are not chased: the new version needs new ones.</param>
    public static ReminderDigest Build(
        IReadOnlyList<Obligation> obligations, IEnumerable<UnsignedPerson> people, DateOnly today,
        IReadOnlyList<OutdatedPolicy>? outdated = null, IEnumerable<CourseStatus>? training = null, int postersMissing = 0,
        IEnumerable<NewHireStatus>? newHires = null)
    {
        outdated ??= [];
        var replaced = outdated.Select(p => p.AdoptedPolicyId).OfType<int>().ToHashSet();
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
            people.Select(p => p with { AdoptedPolicyIds = p.AdoptedPolicyIds.Where(id => !replaced.Contains(id)).ToList() })
                .Where(p => p.Policies > 0).ToList(),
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
