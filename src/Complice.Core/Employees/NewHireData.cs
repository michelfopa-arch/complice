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

    /// <summary>NH-04: the person opened the Ontario poster through Complice's link; recorded the first time only.</summary>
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
