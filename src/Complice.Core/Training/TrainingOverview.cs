using Complice.Core.Employees;
using Complice.Core.Rules;

namespace Complice.Core.Training;

/// <summary>The trainings that apply to one business and where each employee stands.</summary>
public sealed record TrainingSnapshot(IReadOnlyList<CourseStatus> Courses)
{
    public int Missing => Courses.Sum(c => c.Missing);
    public int ExpiringSoon => Courses.Sum(c => c.ExpiringSoon);
    public int Expired => Courses.Sum(c => c.Expired);
    public bool NeedsAttention => Missing + ExpiringSoon + Expired > 0;
}

/// <summary>Gathers courses, records and active employees for a business; the rules stay in <see cref="TrainingStatus"/>.</summary>
public sealed class TrainingOverview(TrainingData training, ObligationData obligations, EmployeeData employees)
{
    public async Task<TrainingSnapshot> ForTenantAsync(int tenantId, string jurisdictionCode, DateOnly today, CancellationToken cancellationToken = default)
    {
        var applicable = await obligations.ForTenantAsync(tenantId, today, cancellationToken);
        // Roadmap #39: the trainings the business imported always apply (they tie to no obligation).
        var all = await training.CoursesForTenantAsync(tenantId, jurisdictionCode, cancellationToken);
        var courses = TrainingStatus.Applicable(all, applicable.Select(o => o.ObligationCode))
            .Concat(all.Where(c => OwnTrainings.IdOf(c.TrainingCode) is not null)).ToList();
        if (courses.Count == 0) return new TrainingSnapshot([]);
        var records = await training.RecordsAsync(tenantId, null, cancellationToken);
        var active = (await employees.ListAsync(tenantId, false, cancellationToken)).Select(e => (e.EmployeeId, e.FullName));
        return new TrainingSnapshot(TrainingStatus.For(courses, records, active, today));
    }
}
