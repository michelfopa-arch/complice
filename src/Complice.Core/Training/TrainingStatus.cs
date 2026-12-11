namespace Complice.Core.Training;

public enum TrainingState { Valid, ExpiringSoon, Expired, Missing }

/// <summary>Where one employee stands for one training: their latest record, if any.</summary>
public sealed record TrainingStatusRow(TrainingCourse Course, int EmployeeId, string FullName, TrainingRecord? Latest, TrainingState State);

/// <summary>A training that applies to the business, with a row per employee who has it or must have it.</summary>
public sealed record CourseStatus(TrainingCourse Course, IReadOnlyList<TrainingStatusRow> Rows)
{
    public int Missing => Rows.Count(r => r.State == TrainingState.Missing);
    public int ExpiringSoon => Rows.Count(r => r.State == TrainingState.ExpiringSoon);
    public int Expired => Rows.Count(r => r.State == TrainingState.Expired);
}

/// <summary>Turns training records into what the owner must act on. No database: the rules only.</summary>
public static class TrainingStatus
{
    /// <summary>A certificate that ends within this many days shows as expiring soon.</summary>
    public const int SoonDays = 60;

    /// <summary>The trainings whose obligation applies to the business.</summary>
    public static IReadOnlyList<TrainingCourse> Applicable(IEnumerable<TrainingCourse> courses, IEnumerable<string> obligationCodes)
    {
        var codes = obligationCodes.ToHashSet(StringComparer.Ordinal);
        return courses.Where(c => codes.Contains(c.ObligationCode)).ToList();
    }

    /// <summary>
    /// For each training: every active employee's latest record. An employee without a record shows only
    /// for a training every employee needs (as missing). Archived employees are left out.
    /// </summary>
    public static IReadOnlyList<CourseStatus> For(
        IEnumerable<TrainingCourse> courses, IEnumerable<TrainingRecord> records,
        IEnumerable<(int EmployeeId, string FullName)> activeEmployees, DateOnly today)
    {
        var employees = activeEmployees.ToList();
        var latest = records
            .GroupBy(r => (r.EmployeeId, r.TrainingCode))
            .ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.CompletedOn).ThenByDescending(r => r.TrainingRecordId).First());

        return courses.Select(course => new CourseStatus(course, employees
            .Select(e => (e, Record: latest.GetValueOrDefault((e.EmployeeId, course.TrainingCode))))
            .Where(x => x.Record is not null || course.EveryEmployee)
            .Select(x => new TrainingStatusRow(course, x.e.EmployeeId, x.e.FullName, x.Record, State(x.Record, today)))
            .OrderBy(r => r.State switch { TrainingState.Expired => 0, TrainingState.Missing => 1, TrainingState.ExpiringSoon => 2, _ => 3 })
            .ThenBy(r => r.FullName, StringComparer.CurrentCulture)
            .ToList())).ToList();
    }

    public static TrainingState State(TrainingRecord? record, DateOnly today)
    {
        if (record is null) return TrainingState.Missing;
        if (record.ExpiresOn is not { } expires) return TrainingState.Valid;
        var end = DateOnly.FromDateTime(expires);
        if (end <= today) return TrainingState.Expired;
        return end <= today.AddDays(SoonDays) ? TrainingState.ExpiringSoon : TrainingState.Valid;
    }
}
