using System.Data;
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

    public bool HasCertificate => FileName is not null;
}

/// <summary>Where a certificate is kept (a key in the file store) and how to send it back.</summary>
public sealed record TrainingFile(string FileKey, string FileName, string ContentType);

/// <param name="ExpiresOn">Null: the course's validity applies, if it has one.</param>
/// <param name="Certificate">The uploaded certificate, already saved in the file store.</param>
public sealed record NewTrainingRecord(
    int EmployeeId, string TrainingCode, DateOnly CompletedOn, DateOnly? ExpiresOn, string? Provider, TrainingFile? Certificate);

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
            return new AddTrainingResult(ex.Number switch
            {
                InvalidDateError => AddTrainingStatus.InvalidDate,
                InvalidError => AddTrainingStatus.Invalid,
                InvalidExpiryError => AddTrainingStatus.InvalidExpiry,
                _ => AddTrainingStatus.PlanRequired,
            });
        }
    }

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
