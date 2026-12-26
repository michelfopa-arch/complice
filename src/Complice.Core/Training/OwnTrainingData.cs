using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Storage;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Training;

/// <summary>An imported training as the owner's list shows it, with its latest version and how many people finished it.</summary>
public sealed record OwnTrainingSummary
{
    public int OwnTrainingId { get; init; }
    public int? ValidMonths { get; init; }
    public int OwnTrainingVersionId { get; init; }
    public string Title { get; init; } = "";
    public string Culture { get; init; } = "en";
    public string Kind { get; init; } = "pdf";
    public string? FileName { get; init; }
    public int? PageCount { get; init; }
    public string? VideoUrl { get; init; }
    public string? VideoHost { get; init; }
    public bool HasQuiz { get; init; }
    public DateTime VersionUtc { get; init; }
    public int Assigned { get; init; }
    public int Done { get; init; }

    public string Code => OwnTrainings.Code(OwnTrainingId);
}

/// <summary>One imported training with its latest version, for its page.</summary>
public sealed record OwnTrainingDetail
{
    public int OwnTrainingId { get; init; }
    public int? ValidMonths { get; init; }
    public int OwnTrainingVersionId { get; init; }
    public string Title { get; init; } = "";
    public string Culture { get; init; } = "en";
    public string Kind { get; init; } = "pdf";
    public string? FileKey { get; init; }
    public string? FileName { get; init; }
    public byte[]? FileSha256 { get; init; }
    public int? FileBytes { get; init; }
    public int? PageCount { get; init; }
    public string? VideoUrl { get; init; }
    public string? VideoHost { get; init; }
    public string? QuizJson { get; init; }
    public byte[] ContentHash { get; init; } = [];
    public DateTime VersionUtc { get; init; }

    public IReadOnlyList<TrainingQuestion> Quiz => OwnTrainingQuiz.FromJson(QuizJson);
}

/// <summary>Where one active person stands for one imported training: done since it was sent, sent, or neither.</summary>
public sealed record OwnTrainingPerson
{
    public int EmployeeId { get; init; }
    public string FullName { get; init; } = "";
    public string? Email { get; init; }
    public DateTime? AssignedUtc { get; init; }
    public DateTime? CompletedUtc { get; init; }
    public string? TypedName { get; init; }
    public string? CompletionQuizJson { get; init; }
    public int? CompletedVersionId { get; init; }

    public bool IsDone => CompletedUtc is not null;
    public bool IsSent => AssignedUtc is not null && !IsDone;

    /// <summary>"4/5": the questions right on the first try, when the training had a quiz.</summary>
    public string? FirstTryScore
    {
        get
        {
            if (string.IsNullOrEmpty(CompletionQuizJson)) return null;
            using var json = JsonDocument.Parse(CompletionQuizJson);
            return json.RootElement.TryGetProperty("questions", out var q) && json.RootElement.TryGetProperty("firstTryRight", out var r)
                ? $"{r.GetInt32()}/{q.GetInt32()}" : null;
        }
    }
}

/// <summary>A new training or a change to one, checked by the page: the PDF already saved in the file store, or the link.</summary>
public sealed record OwnTrainingInput(
    string Title, string Culture, int? ValidMonths, string Kind, OwnTrainingFile? File, VideoLink? Video, IReadOnlyList<TrainingQuestion> Quiz)
{
    public byte[] ContentHash => OwnTrainingContent.Hash(Title, Culture, Kind, File?.Sha256, Video?.Url, Quiz);
}

/// <summary>A training's PDF in the file store, with the fingerprint recorded at upload.</summary>
public sealed record OwnTrainingFile(string FileKey, string FileName, byte[] Sha256, int Bytes, int? PageCount);

public enum OwnTrainingSaveStatus { Saved, PlanRequired, Limit, NotFound }

public sealed record OwnTrainingSaveResult(OwnTrainingSaveStatus Status, int? OwnTrainingId = null, int? VersionId = null, bool Changed = false);

/// <summary>A training one person still has to take (tenant.PendingTraining_List).</summary>
public sealed record PendingTraining
{
    public int EmployeeId { get; init; }
    public int OwnTrainingId { get; init; }
    public string Title { get; init; } = "";
    public string Kind { get; init; } = "pdf";
    public int? PageCount { get; init; }
    public bool HasQuiz { get; init; }

    /// <summary>For the email's estimate: the PDF's minutes when its pages are known, else 5.</summary>
    public int Minutes => OwnTrainings.Minutes(Kind, PageCount, HasQuiz) ?? 5;
}

/// <summary>Where a version's PDF is kept and its fingerprint at upload.</summary>
public sealed record OwnTrainingFileRef(string FileKey, string FileName, byte[] FileSha256);

/// <summary>What the person's link may open: the version's content.</summary>
public sealed record OpenedTraining(string Kind, string? FileKey, string? FileName, byte[]? FileSha256, string? VideoUrl, string? VideoHost);

public enum TrainingCompletionStatus { Done, Already, Changed, NotOpened, Wrong, LinkInvalid, NameRequired }

/// <summary>Calls the imported-training procedures (roadmap #39). Everything runs on a connection for the business (RLS).</summary>
public sealed class OwnTrainingData(SqlConnectionFactory connections)
{
    private const int LimitError = 50190;
    private const int NotFoundError = 50191;
    private const int LinkInvalidError = 50053;
    private const int NameRequiredError = 50023;

    public async Task<IReadOnlyList<OwnTrainingSummary>> ListAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<OwnTrainingSummary>(new CommandDefinition("tenant.OwnTraining_List", new { TenantId = tenantId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>The training and every active person's standing; null when it is unknown to this business or removed.</summary>
    public async Task<(OwnTrainingDetail Training, IReadOnlyList<OwnTrainingPerson> People)?> GetAsync(
        int tenantId, int ownTrainingId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        using var results = await connection.QueryMultipleAsync(new CommandDefinition("tenant.OwnTraining_Get",
            new { TenantId = tenantId, OwnTrainingId = ownTrainingId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        var training = await results.ReadSingleOrDefaultAsync<OwnTrainingDetail>();
        var people = (await results.ReadAsync<OwnTrainingPerson>()).AsList();
        return training is null ? null : (training, people);
    }

    public async Task<OwnTrainingSaveResult> SaveAsync(
        int tenantId, int actorUserId, int? ownTrainingId, OwnTrainingInput input, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var row = await connection.QuerySingleAsync<(int OwnTrainingId, int OwnTrainingVersionId, bool Changed)>(new CommandDefinition(
                "tenant.OwnTraining_Save", new
                {
                    TenantId = tenantId, ActorUserId = actorUserId, OwnTrainingId = ownTrainingId,
                    input.Title, input.Culture, input.Kind,
                    input.File?.FileKey, input.File?.FileName, FileSha256 = input.File?.Sha256, FileBytes = input.File?.Bytes, input.File?.PageCount,
                    VideoUrl = input.Video?.Url, VideoHost = input.Video?.Host,
                    QuizJson = OwnTrainingQuiz.ToJson(input.Quiz), input.ContentHash, input.ValidMonths,
                    MaxTrainings = OwnTrainings.MaxPerBusiness,
                }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new OwnTrainingSaveResult(OwnTrainingSaveStatus.Saved, row.OwnTrainingId, row.OwnTrainingVersionId, row.Changed);
        }
        catch (SqlException ex) when (ex.Number is LimitError or NotFoundError || Billing.BillingData.IsPlanRequired(ex))
        {
            return new OwnTrainingSaveResult(ex.Number switch
            {
                LimitError => OwnTrainingSaveStatus.Limit,
                NotFoundError => OwnTrainingSaveStatus.NotFound,
                _ => OwnTrainingSaveStatus.PlanRequired,
            });
        }
    }

    /// <summary>Every training someone still has to take, for the per-person link's emails.</summary>
    public async Task<IReadOnlyList<PendingTraining>> PendingAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<PendingTraining>(new CommandDefinition("tenant.PendingTraining_List", new { TenantId = tenantId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>Removes the training from the list; its proof stays. False when there was nothing to remove.</summary>
    public async Task<bool> RemoveAsync(int tenantId, int actorUserId, int ownTrainingId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.OwnTraining_Remove",
            new { TenantId = tenantId, ActorUserId = actorUserId, OwnTrainingId = ownTrainingId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken)) == 1;
    }

    /// <summary>The PDF of one version of this business, for the owner; null for a video or another business's version.</summary>
    public async Task<OwnTrainingFileRef?> GetFileAsync(int tenantId, int versionId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<OwnTrainingFileRef>(new CommandDefinition(
            "tenant.OwnTraining_GetFile", new { TenantId = tenantId, OwnTrainingVersionId = versionId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>
    /// Sends the training to these people: the ones not already to take it or done since are assigned it. Returns who was
    /// assigned now; null when the training is gone. Throws <see cref="Billing.PlanRequiredException"/> on the free plan.
    /// </summary>
    public async Task<IReadOnlyList<int>?> AssignAsync(
        int tenantId, int actorUserId, int ownTrainingId, IEnumerable<int> employeeIds, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            return (await connection.QueryAsync<int>(new CommandDefinition("tenant.TrainingAssignment_Add", new
            {
                TenantId = tenantId, ActorUserId = actorUserId, OwnTrainingId = ownTrainingId,
                EmployeeIdsJson = JsonSerializer.Serialize(employeeIds.Distinct()),
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
        }
        catch (SqlException ex) when (ex.Number == NotFoundError)
        {
            return null;
        }
        catch (SqlException ex) when (Billing.BillingData.IsPlanRequired(ex))
        {
            throw new Billing.PlanRequiredException();
        }
    }

    /// <summary>
    /// The person opens a version through their link: records the first open of the version to take. Null when the link or
    /// the version does not qualify (another person's, another business's, not sent, past the link's date).
    /// </summary>
    public async Task<OpenedTraining?> OpenAsync(int tenantId, string token, int versionId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<OpenedTraining>(new CommandDefinition("tenant.SigningTraining_Open",
            new { TenantId = tenantId, TokenHash = LoginCodes.HashLinkToken(token), OwnTrainingVersionId = versionId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>The person confirms the training with their typed name; <paramref name="answers"/>: the choice picked per question, in order.</summary>
    public async Task<TrainingCompletionStatus> CompleteAsync(
        int tenantId, string token, int versionId, string typedName, string culture, IReadOnlyList<int> answers, string? nameEntry,
        string? ipAddress, string? userAgent, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var row = await connection.QuerySingleAsync<(string Result, int? TrainingCompletionId)>(new CommandDefinition("tenant.TrainingCompletion_Add", new
            {
                TenantId = tenantId, TokenHash = LoginCodes.HashLinkToken(token), OwnTrainingVersionId = versionId,
                TypedName = typedName, Culture = culture, AnswersJson = JsonSerializer.Serialize(answers), NameEntry = nameEntry,
                IpAddress = ipAddress, UserAgent = userAgent,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return row.Result switch
            {
                "done" => TrainingCompletionStatus.Done,
                "already" => TrainingCompletionStatus.Already,
                "not_opened" => TrainingCompletionStatus.NotOpened,
                "wrong" => TrainingCompletionStatus.Wrong,
                _ => TrainingCompletionStatus.Changed,
            };
        }
        catch (SqlException ex) when (ex.Number is LinkInvalidError or NameRequiredError)
        {
            return ex.Number == LinkInvalidError ? TrainingCompletionStatus.LinkInvalid : TrainingCompletionStatus.NameRequired;
        }
    }
}

/// <summary>
/// The PDFs of imported trainings in the business's folder of the file store (AD-8): "tenants/{business}/training-files/
/// {random}.pdf", saved byte-identical. A file is served only while it still has the fingerprint recorded at upload.
/// </summary>
public sealed class OwnTrainingFiles(IFileStore files)
{
    public async Task<string> SaveAsync(Guid tenantPublicId, byte[] content, CancellationToken cancellationToken = default)
    {
        var key = ProofFile.NewKey(tenantPublicId, OwnTrainings.FileFolder, ".pdf");
        await files.SaveAsync(key, new MemoryStream(content, writable: false), "application/pdf", cancellationToken);
        return key;
    }

    /// <summary>The bytes, checked against <paramref name="sha256"/>; null when missing or changed.</summary>
    public async Task<byte[]?> ReadAsync(string fileKey, byte[] sha256, CancellationToken cancellationToken = default)
    {
        await using var stream = await files.OpenReadAsync(fileKey, cancellationToken);
        if (stream is null) return null;
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();
        return CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), sha256) ? bytes : null;
    }
}
