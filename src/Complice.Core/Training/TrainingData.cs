using System.Data;
using System.Text.Json;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Training;

/// <summary>A training a law asks for (rules.TrainingCourse).</summary>
public sealed record TrainingCourse
{
    public string TrainingCode { get; init; } = "";
    public string ObligationCode { get; init; } = "";
    public string TitleEn { get; init; } = "";
    public string TitleFr { get; init; } = "";
    public string? HintEn { get; init; }
    public string? HintFr { get; init; }
    /// <summary>How long a certificate stays valid; null when it does not expire.</summary>
    public int? ValidMonths { get; init; }
    /// <summary>Every employee must have it; otherwise only those who need it.</summary>
    public bool EveryEmployee { get; init; }

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
    public string? Hint(string culture) => culture == "fr" ? HintFr : HintEn;
}

/// <summary>An employee's completed training, as recorded by the business.</summary>
public sealed record TrainingRecord
{
    public int TrainingRecordId { get; init; }
    public int EmployeeId { get; init; }
    public string FullName { get; init; } = "";
    public bool IsArchived { get; init; }
    public string TrainingCode { get; init; } = "";
    public DateTime CompletedOn { get; init; }
    public DateTime? ExpiresOn { get; init; }
    public string? Provider { get; init; }
    /// <summary>The certificate's file name, when one was uploaded.</summary>
    public string? FileName { get; init; }
    public DateTime RecordedUtc { get; init; }
    /// <summary>Roadmap #39: the person took the business's own training through their link (and confirmed with their name).</summary>
    public int? TrainingCompletionId { get; init; }

    public bool HasCertificate => FileName is not null;
    public bool ThroughLink => TrainingCompletionId is not null;
}

/// <summary>Where a certificate is kept (a key in the file store) and how to send it back.</summary>
public sealed record TrainingFile(string FileKey, string FileName, string ContentType);

/// <param name="ExpiresOn">Null: the course's validity applies, if it has one.</param>
/// <param name="Certificate">The uploaded certificate, already saved in the file store.</param>
public sealed record NewTrainingRecord(
    int EmployeeId, string TrainingCode, DateOnly CompletedOn, DateOnly? ExpiresOn, string? Provider, TrainingFile? Certificate);

/// <summary>One training several people attended together (roadmap #95): one record each, same day, same details.</summary>
/// <param name="ExpiresOn">Null: the course's validity applies, if it has one.</param>
/// <param name="Certificate">The uploaded certificate (a class list, for example), already saved in the file store; shared by every record.</param>
public sealed record NewTrainingSession(
    IReadOnlyCollection<int> EmployeeIds, string TrainingCode, DateOnly CompletedOn, DateOnly? ExpiresOn, string? Provider, TrainingFile? Certificate);

/// <summary>The outcome of recording a session: the new record ids when <see cref="AddTrainingStatus.Added"/>.</summary>
public sealed record AddTrainingSessionResult(AddTrainingStatus Status, IReadOnlyList<int> TrainingRecordIds);

public enum AddTrainingStatus { Added, InvalidDate, Invalid, InvalidExpiry, PlanRequired }

public sealed record AddTrainingResult(AddTrainingStatus Status, int? TrainingRecordId = null);

/// <summary>Calls the training procedures. Records are kept per business (AD-4).</summary>
public sealed class TrainingData(SqlConnectionFactory connections)
{
    private const int InvalidDateError = 50031;
    private const int InvalidError = 50070;
    private const int InvalidExpiryError = 50071;

    public async Task<IReadOnlyList<TrainingCourse>> CoursesAsync(string jurisdictionCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<TrainingCourse>(new CommandDefinition(
            "rules.TrainingCourse_List", new { JurisdictionCode = jurisdictionCode },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>
    /// The courses of the province and, after them, the trainings this business imported (roadmap #39, "own-{id}"): those
    /// tie to no obligation (Complice never says they meet one) and list only the people who have a record.
    /// </summary>
    public async Task<IReadOnlyList<TrainingCourse>> CoursesForTenantAsync(int tenantId, string jurisdictionCode, CancellationToken cancellationToken = default)
    {
        var courses = (await CoursesAsync(jurisdictionCode, cancellationToken)).ToList();
        courses.AddRange((await new OwnTrainingData(connections).ListAsync(tenantId, cancellationToken)).Select(AsCourse));
        return courses;
    }

    /// <summary>An imported training as a course: same title in both languages (the owner's), no obligation, its validity.</summary>
    public static TrainingCourse AsCourse(OwnTrainingSummary own) => new()
    {
        TrainingCode = own.Code, ObligationCode = "", TitleEn = own.Title, TitleFr = own.Title, ValidMonths = own.ValidMonths, EveryEmployee = false,
    };

    /// <summary>The records that were not removed, newest first; only one employee's when <paramref name="employeeId"/> is set.</summary>
    public async Task<IReadOnlyList<TrainingRecord>> RecordsAsync(int tenantId, int? employeeId = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<TrainingRecord>(new CommandDefinition(
            "tenant.TrainingRecord_List", new { TenantId = tenantId, EmployeeId = employeeId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<AddTrainingResult> AddAsync(int tenantId, int actorUserId, NewTrainingRecord record, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var id = await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.TrainingRecord_Add", new
            {
                TenantId = tenantId,
                ActorUserId = actorUserId,
                record.EmployeeId,
                record.TrainingCode,
                CompletedOn = record.CompletedOn.ToDateTime(TimeOnly.MinValue),
                ExpiresOn = record.ExpiresOn?.ToDateTime(TimeOnly.MinValue),
                record.Provider,
                record.Certificate?.FileKey,
                record.Certificate?.FileName,
                record.Certificate?.ContentType,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new AddTrainingResult(AddTrainingStatus.Added, id);
        }
        catch (SqlException ex) when (ex.Number is InvalidDateError or InvalidError or InvalidExpiryError || Billing.BillingData.IsPlanRequired(ex))
        {
            return new AddTrainingResult(Status(ex));
        }
    }

    /// <summary>
    /// Records everyone who attended in one call (tenant.TrainingRecord_AddMany): all or nothing, one journal entry each.
    /// </summary>
    public async Task<AddTrainingSessionResult> AddManyAsync(int tenantId, int actorUserId, NewTrainingSession session, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var ids = (await connection.QueryAsync<int>(new CommandDefinition("tenant.TrainingRecord_AddMany", new
            {
                TenantId = tenantId,
                ActorUserId = actorUserId,
                EmployeeIdsJson = JsonSerializer.Serialize(session.EmployeeIds.Distinct()),
                session.TrainingCode,
                CompletedOn = session.CompletedOn.ToDateTime(TimeOnly.MinValue),
                ExpiresOn = session.ExpiresOn?.ToDateTime(TimeOnly.MinValue),
                session.Provider,
                session.Certificate?.FileKey,
                session.Certificate?.FileName,
                session.Certificate?.ContentType,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
            return new AddTrainingSessionResult(AddTrainingStatus.Added, ids);
        }
        catch (SqlException ex) when (ex.Number is InvalidDateError or InvalidError or InvalidExpiryError || Billing.BillingData.IsPlanRequired(ex))
        {
            return new AddTrainingSessionResult(Status(ex), []);
        }
    }

    private static AddTrainingStatus Status(SqlException ex) => ex.Number switch
    {
        InvalidDateError => AddTrainingStatus.InvalidDate,
        InvalidError => AddTrainingStatus.Invalid,
        InvalidExpiryError => AddTrainingStatus.InvalidExpiry,
        _ => AddTrainingStatus.PlanRequired,
    };

    /// <summary>Marks a record entered by mistake as removed. False when there was nothing to remove.</summary>
    public async Task<bool> RemoveAsync(int tenantId, int actorUserId, int trainingRecordId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(new CommandDefinition(
            "tenant.TrainingRecord_Remove", new { TenantId = tenantId, ActorUserId = actorUserId, TrainingRecordId = trainingRecordId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken)) == 1;
    }

    public async Task<TrainingFile?> GetFileAsync(int tenantId, int trainingRecordId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<TrainingFile>(new CommandDefinition(
            "tenant.TrainingRecord_GetFile", new { TenantId = tenantId, TrainingRecordId = trainingRecordId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}
