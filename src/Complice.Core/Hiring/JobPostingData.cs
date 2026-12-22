using System.Data;
using Complice.Core.Data;
using Complice.Core.Tools;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Hiring;

/// <summary>A saved job posting: what the owner typed in the builder (roadmap #121).</summary>
public sealed record SavedJobPosting
{
    public int JobPostingId { get; init; }
    public string Title { get; init; } = "";
    public string Duties { get; init; } = "";
    public string? Qualifications { get; init; }
    public decimal? PayMin { get; init; }
    public decimal? PayMax { get; init; }
    public string PayPeriod { get; init; } = "hour";
    public decimal? HoursPerWeek { get; init; }
    public bool? ExistingVacancy { get; init; }
    public bool? UsesAi { get; init; }
    public int? EmployeeCount { get; init; }
    public DateTime UpdatedUtc { get; init; }

    public JobPostingInput ToInput() => new()
    {
        Title = Title, Duties = Duties, Qualifications = Qualifications, PayMin = PayMin, PayMax = PayMax,
        PayPeriod = JobPostingData.ParsePeriod(PayPeriod), HoursPerWeek = HoursPerWeek,
        ExistingVacancy = ExistingVacancy, UsesAi = UsesAi, EmployeeCount = EmployeeCount,
    };
}

public enum SaveJobPostingStatus { Saved, NotAllowed, OntarioOnly, TitleRequired, PayInvalid, NotFound }

public sealed record SaveJobPostingResult(SaveJobPostingStatus Status, int? JobPostingId = null);

/// <summary>Calls the job posting procedures. Every call runs on the business's connection.</summary>
public sealed class JobPostingData(SqlConnectionFactory connections)
{
    private const int MemberRequiredError = 50210;
    private const int OntarioOnlyError = 50211;
    private const int TitleRequiredError = 50212;
    private const int PayInvalidError = 50213;
    private const int NotFoundError = 50214;

    public static string PeriodCode(PayPeriod period) => period switch
    {
        PayPeriod.Month => "month",
        PayPeriod.Year => "year",
        _ => "hour",
    };

    public static PayPeriod ParsePeriod(string? code) => code switch
    {
        "month" => PayPeriod.Month,
        "year" => PayPeriod.Year,
        _ => PayPeriod.Hour,
    };

    public async Task<IReadOnlyList<SavedJobPosting>> ListAsync(int tenantId, int actorUserId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<SavedJobPosting>(new CommandDefinition("tenant.JobPosting_List",
            new { TenantId = tenantId, ActorUserId = actorUserId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>Saves a posting (<paramref name="jobPostingId"/> null) or updates one.</summary>
    public async Task<SaveJobPostingResult> SaveAsync(
        int tenantId, int actorUserId, int? jobPostingId, JobPostingInput input, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var id = await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.JobPosting_Save", new
            {
                TenantId = tenantId, ActorUserId = actorUserId, JobPostingId = jobPostingId,
                input.Title, input.Duties, input.Qualifications, input.PayMin, input.PayMax,
                PayPeriod = PeriodCode(input.PayPeriod), input.HoursPerWeek, input.ExistingVacancy, input.UsesAi, input.EmployeeCount,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new SaveJobPostingResult(SaveJobPostingStatus.Saved, id);
        }
        catch (SqlException ex) when (ex.Number is >= MemberRequiredError and <= NotFoundError)
        {
            return new SaveJobPostingResult(ex.Number switch
            {
                MemberRequiredError => SaveJobPostingStatus.NotAllowed,
                OntarioOnlyError => SaveJobPostingStatus.OntarioOnly,
                TitleRequiredError => SaveJobPostingStatus.TitleRequired,
                PayInvalidError => SaveJobPostingStatus.PayInvalid,
                _ => SaveJobPostingStatus.NotFound,
            });
        }
    }

    /// <summary>False when there was no such posting in this business.</summary>
    public async Task<bool> DeleteAsync(int tenantId, int actorUserId, int jobPostingId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<bool>(new CommandDefinition("tenant.JobPosting_Delete",
            new { TenantId = tenantId, ActorUserId = actorUserId, JobPostingId = jobPostingId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}
