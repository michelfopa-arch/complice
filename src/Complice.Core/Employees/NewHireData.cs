using System.Data;
using Complice.Core.Auth;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Employees;

/// <summary>An active employee with a start date, and when each new-hire step was last done.</summary>
public sealed record NewHire
{
    public int EmployeeId { get; init; }
    public string FullName { get; init; } = "";
    public string? Email { get; init; }
    public DateTime StartedOn { get; init; }
    /// <summary>When the employee was added to Complice (UTC).</summary>
    public DateTime AddedUtc { get; init; }
    /// <summary>The owner's answer when adding the person by hand (roadmap #87): false "already working here". Null: not asked.</summary>
    public bool? AddedAsNewHire { get; init; }
    public DateTime? PackSentOn { get; init; }
    /// <summary>When the latest pack was emailed (UTC): sending again within 24 hours asks first (NH-02).</summary>
    public DateTime? PackSentUtc { get; init; }
    /// <summary>Ontario (NH-04): the day a pack email linked to the poster PDF; never "given" by itself.</summary>
    public DateTime? EsaPosterLinkOn { get; init; }
    /// <summary>Ontario: the first day the person opened the poster through Complice's link.</summary>
    public DateTime? EsaPosterOpenedOn { get; init; }
    /// <summary>How the owner gave the poster: printed, email or link (<see cref="NewHireSteps"/>); null before NH-04.</summary>
    public string? EsaPosterMethod { get; init; }
    public DateTime? EsaPosterOn { get; init; }
    public DateTime? JobInfoOn { get; init; }
    public DateTime? SafetyInfoOn { get; init; }
    /// <summary>Québec (roadmap #103): the first day the person opened the CNESST rights page through Complice's link.</summary>
    public DateTime? RightsOpenedOn { get; init; }
    /// <summary>Roadmap #103: when every step of the new-hire pack was done (UTC); the owners were emailed then.</summary>
    public DateTime? PackDoneUtc { get; init; }
}

/// <summary>
/// Roadmap #103 (NH-08): where a new hire stands on their new-hire pack, as the owner sees it: "2 of 4 done". The steps
/// are their rights (Ontario: the poster opened through the link or recorded as given; Québec: the CNESST page opened
/// through the link) and one step per policy in force to sign. Computed, never stored.
/// </summary>
/// <param name="RightsDoneOn">The day the rights step was done; null when not yet.</param>
/// <param name="Signed">Policies in force the person has signed.</param>
/// <param name="Policies">Policies in force (every one applies to every employee).</param>
public sealed record NewHirePack(DateOnly? RightsDoneOn, int Signed, int Policies)
{
    public int Total => 1 + Policies;
    public int Done => (RightsDoneOn is null ? 0 : 1) + Math.Min(Signed, Policies);
    public bool IsComplete => Done == Total;

    /// <summary>The rights step for the business's province: the first open through the link, else (Ontario) the day the
    /// owner recorded the poster as given.</summary>
    public static DateOnly? RightsDone(NewHire hire, string jurisdictionCode)
    {
        var dates = jurisdictionCode == "QC" ? new[] { hire.RightsOpenedOn } : new[] { hire.EsaPosterOpenedOn, hire.EsaPosterOn };
        return dates.Where(d => d is not null).Select(d => DateOnly.FromDateTime(d!.Value)).Order().Cast<DateOnly?>().FirstOrDefault();
    }

    public static NewHirePack For(NewHire hire, string jurisdictionCode, int signed, int policies) =>
        new(RightsDone(hire, jurisdictionCode), signed, policies);

    /// <summary>Reading speed for the minutes a new hire is shown (the same as the QA report's estimate).</summary>
    public const int WordsPerMinute = 200;

    /// <summary>Minutes to read a text at <see cref="WordsPerMinute"/>, rounded up; at least one.</summary>
    public static int ReadingMinutes(string text)
    {
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        return Math.Max(1, (words + WordsPerMinute - 1) / WordsPerMinute);
    }
}

/// <summary>
/// One line of the dashboard block "New hires" (roadmap #103, NH-08): the person, their pack and the owner's own steps.
/// </summary>
public sealed record NewHireLine(NewHireStatus Status, NewHirePack Pack)
{
    public NewHire Employee => Status.Employee;
    public DateOnly FirstDay => DateOnly.FromDateTime(Status.Employee.StartedOn);
    /// <summary>Red: the first day has passed and pack steps are left.</summary>
    public bool IsLate(DateOnly today) => today > FirstDay && !Pack.IsComplete;

    /// <summary>
    /// Kept on the dashboard until every pack step is done and the first day has passed, within the pack's 30 days
    /// after the first day (the rights step's window); and, as before, while the owner has a step of their own left.
    /// </summary>
    public bool IsShown(DateOnly today) =>
        !Status.IsComplete || (today <= FirstDay.AddDays(NewHireData.EsaPosterDays) && (!Pack.IsComplete || today <= FirstDay));
}

public static class NewHireSteps
{
    public const string EsaPoster = "esa_poster";
    public const string JobInfo = "job_info";
    public const string SafetyInfo = "safety_info";

    /// <summary>How the owner gave the Ontario poster (NH-04): a printed copy, by email, or a link to it.</summary>
    public static readonly IReadOnlyList<string> PosterMethods = ["printed", "email", "link"];

    /// <summary>The steps an owner may record by hand.</summary>
    public static bool IsRecordable(string? step) => step is EsaPoster or JobInfo or SafetyInfo;
}

/// <summary>Something the law asks the owner to give a new employee by a date.</summary>
/// <param name="StepCode">A <see cref="NewHireSteps"/> code.</param>
public sealed record NewHireTask(string StepCode, DateOnly DueOn, DateOnly? DoneOn)
{
    public bool IsDone => DoneOn is not null;
    public bool IsOverdue(DateOnly today) => !IsDone && today > DueOn;
}

/// <summary>A new employee and what is still to give them.</summary>
public sealed record NewHireStatus(NewHire Employee, IReadOnlyList<NewHireTask> Tasks)
{
    public IEnumerable<NewHireTask> Open => Tasks.Where(t => !t.IsDone);
    public bool IsComplete => Tasks.All(t => t.IsDone);
}

public enum SendPackStatus { Sent, Invalid, PlanRequired }

/// <summary>The new-hire steps and pack (AD-7, AD-9). The deadlines are rules only, in <see cref="Tasks"/>.</summary>
public sealed class NewHireData(SqlConnectionFactory connections)
{
    /// <summary>Days to give the employment standards poster: ESA s. 2(5) (a copy to each employee) and 2(7) (within 30
    /// days of the day the person becomes an employee). Counted here from the first day.</summary>
    public const int EsaPosterDays = 30;

    /// <summary>The written job information is owed to people who start on or after this day (ESA s. 2.1, in force July 1, 2025).</summary>
    public static readonly DateOnly JobInfoSince = new(2025, 7, 1);

    /// <summary>
    /// QA-003: someone added to Complice more than this many days after their first day was already on staff, not a new
    /// hire: no new-hire steps, no "new employee" alert, nothing in the weekly reminder. 30 days is the longest new-hire
    /// deadline (the Ontario poster, <see cref="EsaPosterDays"/>), so a person added while a deadline can still be met
    /// is tracked, and staff loaded when the business joins (often years after they started) are not.
    /// </summary>
    public const int NewHireWindowDays = 30;

    /// <summary>
    /// True when the employee started at most <see cref="NewHireWindowDays"/> days before being added (or starts later).
    /// Never for someone the owner added as "already working here" (roadmap #87): their date may be approximate.
    /// </summary>
    public static bool IsNewHire(NewHire hire) =>
        hire.AddedAsNewHire is not false
        && DateOnly.FromDateTime(hire.StartedOn) >= DateOnly.FromDateTime(hire.AddedUtc).AddDays(-NewHireWindowDays);

    private const int InvalidDateError = 50031;
    private const int InvalidError = 50073;

    /// <summary>
    /// What to give a new employee. In Ontario: the employment standards poster within 30 days of starting, and,
    /// when the business has 25 or more employees (<paramref name="jobInfoApplies"/>), the written job information
    /// before the first day, for people who started on or after <see cref="JobInfoSince"/>. In Québec: the
    /// information on the risks of their work and how to work safely (LSST s. 51), by the first day.
    /// </summary>
    public static NewHireStatus Tasks(NewHire hire, string jurisdictionCode, bool jobInfoApplies)
    {
        var started = DateOnly.FromDateTime(hire.StartedOn);
        if (jurisdictionCode == "QC")
            return new NewHireStatus(hire, [new NewHireTask(NewHireSteps.SafetyInfo, started, ToDate(hire.SafetyInfoOn))]);

        var tasks = new List<NewHireTask>();
        if (jobInfoApplies && started >= JobInfoSince)
            tasks.Add(new NewHireTask(NewHireSteps.JobInfo, started, ToDate(hire.JobInfoOn)));
        tasks.Add(new NewHireTask(NewHireSteps.EsaPoster, started.AddDays(EsaPosterDays), ToDate(hire.EsaPosterOn)));
        return new NewHireStatus(hire, tasks);
    }

    public async Task<IReadOnlyList<NewHire>> ListAsync(int tenantId, int? employeeId = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<NewHire>(new CommandDefinition("tenant.NewHire_List",
            new { TenantId = tenantId, EmployeeId = employeeId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>The new employees (<see cref="IsNewHire"/>) with something still to give them, soonest deadline first.</summary>
    public async Task<IReadOnlyList<NewHireStatus>> OpenAsync(int tenantId, string jurisdictionCode, bool jobInfoApplies, CancellationToken cancellationToken = default) =>
        (await ListAsync(tenantId, null, cancellationToken))
            .Where(IsNewHire)
            .Select(h => Tasks(h, jurisdictionCode, jobInfoApplies))
            .Where(s => !s.IsComplete)
            .OrderBy(s => s.Open.Min(t => t.DueOn))
            .ToList();

    /// <summary>
    /// Roadmap #103 (NH-08): the dashboard's new hires, one line each with their pack ("2 of 4 done"), kept until every
    /// step is done and the first day has passed (<see cref="NewHireLine.IsShown"/>). Soonest first day first.
    /// <paramref name="staff"/>: the active employees with their signed count (EmployeeData.ListAsync).
    /// </summary>
    public async Task<IReadOnlyList<NewHireLine>> LinesAsync(int tenantId, string jurisdictionCode, bool jobInfoApplies,
        IReadOnlyList<Employee> staff, DateOnly today, CancellationToken cancellationToken = default)
    {
        var counts = staff.ToDictionary(e => e.EmployeeId);
        return (await ListAsync(tenantId, null, cancellationToken))
            .Where(IsNewHire)
            .Select(h => new NewHireLine(Tasks(h, jurisdictionCode, jobInfoApplies), NewHirePack.For(h, jurisdictionCode,
                counts.GetValueOrDefault(h.EmployeeId)?.SignedCount ?? 0, counts.GetValueOrDefault(h.EmployeeId)?.PolicyCount ?? 0)))
            .Where(l => l.IsShown(today))
            .OrderBy(l => l.FirstDay).ThenBy(l => l.Employee.FullName)
            .ToList();
    }

    /// <summary>
    /// Roadmap #103 (NH-08): when the new hire has just done every step of their pack, records it once and queues the
    /// owners' email (<paramref name="ownerNotes"/>, one per language). True when it was recorded now.
    /// </summary>
    public async Task<bool> PackFinishedAsync(int tenantId, int employeeId, IReadOnlyList<OwnerNote> ownerNotes, CancellationToken cancellationToken = default)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(ownerNotes.Select(n => new { culture = n.Culture, subject = n.Subject, html = n.HtmlBody, text = n.TextBody }));
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<bool>(new CommandDefinition("tenant.NewHirePack_Finished",
            new { TenantId = tenantId, EmployeeId = employeeId, OwnerNotesJson = json },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Records a step done by hand; for the poster, <paramref name="method"/> says how it was given (NH-04).
    /// False when the date, the method or the employee is not valid.</summary>
    public async Task<bool> RecordStepAsync(int tenantId, int actorUserId, int employeeId, string stepCode, DateOnly doneOn,
        CancellationToken cancellationToken = default, string? method = null)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition("tenant.NewHireStep_Record", new
            {
                TenantId = tenantId, ActorUserId = actorUserId, EmployeeId = employeeId, StepCode = stepCode,
                DoneOn = doneOn.ToDateTime(TimeOnly.MinValue), Method = method,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return true;
        }
        catch (SqlException ex) when (ex.Number is InvalidDateError or InvalidError)
        {
            return false;
        }
    }

    /// <summary>NH-04: the person opened the Ontario poster through Complice's link; recorded the first time only.
    /// Roadmap #103: in Québec, the CNESST rights page ('rights_open').</summary>
    public async Task PosterOpenedAsync(int tenantId, int employeeId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition("tenant.NewHirePoster_Opened", new { TenantId = tenantId, EmployeeId = employeeId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Queues the pack email (one sensitive message) and creates its per-person signing link (roadmap #87),
    /// made only when something is pending. <paramref name="token"/> is the link's secret: only its hash is stored.
    /// Returns how many policies the employee has to sign.</summary>
    public async Task<(SendPackStatus Status, int Pending)> SendPackAsync(
        int tenantId, int actorUserId, int employeeId, string subject, string html, string text, string token,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var created = await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.NewHirePack_Send", new
            {
                TenantId = tenantId, ActorUserId = actorUserId, EmployeeId = employeeId,
                Subject = subject, HtmlBody = html, TextBody = text, TokenHash = LoginCodes.HashLinkToken(token),
                ValidDays = EmployeeData.LinkValidDays,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return (SendPackStatus.Sent, created);
        }
        catch (SqlException ex) when (ex.Number == InvalidError || Billing.BillingData.IsPlanRequired(ex))
        {
            return (ex.Number == InvalidError ? SendPackStatus.Invalid : SendPackStatus.PlanRequired, 0);
        }
    }

    private static DateOnly? ToDate(DateTime? value) => value is { } date ? DateOnly.FromDateTime(date) : null;
}
