-- A person confirms an imported training through their link, with their typed name (roadmap #39). Runs on a connection
-- for the token's business. In one transaction: the completion (insert-only proof: the version's fingerprint, when it
-- was first opened, the quiz, the name typed, IP and device), a tenant.TrainingRecord ('own-{OwnTrainingId}', expiry
-- from the training's validity, RecordedByUserId: who sent it), and a 'training.completed' journal entry with the
-- fingerprint. The per-person link is used up when nothing is left: no policy to sign and no training to take.
-- @AnswersJson: the choice index picked for each question, in order, for example [0,2,1].
-- Result: 'done' (with TrainingCompletionId); 'already' (this version is done, nothing added); 'changed' (the business
-- changed or removed the training since the page was shown); 'not_opened' (the file or video of this version was not
-- opened through the link); 'wrong' (an answer is missing or wrong: the first try's score is kept, nothing added).
-- Errors: 50053 SIGNING_LINK_INVALID (unknown, used, expired or another business's link, archived person, not a
-- per-person link, a training not sent to this person), 50023 NAME_REQUIRED.
CREATE PROCEDURE [tenant].[TrainingCompletion_Add]
    @TenantId             INT,
    @TokenHash            BINARY(32),
    @OwnTrainingVersionId INT,
    @TypedName            NVARCHAR(200),
    @Culture              CHAR(2),
    @AnswersJson          NVARCHAR(1000) = NULL,
    @NameEntry            VARCHAR(5)     = NULL,
    @IpAddress            VARCHAR(45)    = NULL,
    @UserAgent            NVARCHAR(500)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @TypedName = LTRIM(RTRIM(@TypedName));
    IF @AnswersJson IS NULL OR ISJSON(@AnswersJson) = 0
        SET @AnswersJson = N'[]';
    IF @Culture NOT IN ('en', 'fr') SET @Culture = 'en';

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @SigningTokenId INT, @EmployeeId INT;

    BEGIN TRANSACTION;

    -- UPDLOCK: two tabs posting through the same link complete one after the other.
    SELECT @SigningTokenId = [SigningTokenId], @EmployeeId = [EmployeeId]
    FROM [auth].[SigningToken] WITH (UPDLOCK, ROWLOCK)
    WHERE [TokenHash] = @TokenHash AND [TenantId] = @TenantId AND [UsedUtc] IS NULL AND [ExpiresUtc] > @Now AND [AdoptedPolicyId] IS NULL;

    IF @SigningTokenId IS NULL OR NOT EXISTS
        (SELECT 1 FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [IsArchived] = 0)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50053, N'SIGNING_LINK_INVALID', 1;
    END;

    DECLARE @OwnTrainingId INT = (SELECT [OwnTrainingId] FROM [tenant].[OwnTrainingVersion]
                                  WHERE [TenantId] = @TenantId AND [OwnTrainingVersionId] = @OwnTrainingVersionId);
    DECLARE @AssignmentId INT, @PendingVersionId INT;
    SELECT @AssignmentId = [TrainingAssignmentId], @PendingVersionId = [OwnTrainingVersionId]
    FROM [tenant].[fn_PendingTrainings](@TenantId)
    WHERE [EmployeeId] = @EmployeeId AND [OwnTrainingId] = @OwnTrainingId;

    IF @AssignmentId IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        IF EXISTS (SELECT 1 FROM [tenant].[TrainingCompletion]
                   WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [OwnTrainingVersionId] = @OwnTrainingVersionId)
        BEGIN
            SELECT 'already' AS [Result], CAST(NULL AS INT) AS [TrainingCompletionId];
            RETURN;
        END;
        IF EXISTS (SELECT 1 FROM [tenant].[TrainingAssignment]
                   WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [OwnTrainingId] = @OwnTrainingId)
        BEGIN
            SELECT 'changed' AS [Result], CAST(NULL AS INT) AS [TrainingCompletionId];   -- removed meanwhile
            RETURN;
        END;
        THROW 50053, N'SIGNING_LINK_INVALID', 1;
    END;

    IF @PendingVersionId <> @OwnTrainingVersionId
    BEGIN
        ROLLBACK TRANSACTION;
        SELECT 'changed' AS [Result], CAST(NULL AS INT) AS [TrainingCompletionId];
        RETURN;
    END;

    DECLARE @OpenedUtc DATETIME2(0), @FirstTry INT;
    SELECT @OpenedUtc = [OpenedUtc], @FirstTry = [FirstTryRight]
    FROM [tenant].[TrainingAssignment] WITH (UPDLOCK)
    WHERE [TenantId] = @TenantId AND [TrainingAssignmentId] = @AssignmentId AND [OpenedVersionId] = @OwnTrainingVersionId;
    IF @OpenedUtc IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        SELECT 'not_opened' AS [Result], CAST(NULL AS INT) AS [TrainingCompletionId];
        RETURN;
    END;

    DECLARE @Quiz NVARCHAR(4000), @ContentHash BINARY(32), @Title NVARCHAR(200);
    SELECT @Quiz = [QuizJson], @ContentHash = [ContentHash], @Title = [Title]
    FROM [tenant].[OwnTrainingVersion] WHERE [TenantId] = @TenantId AND [OwnTrainingVersionId] = @OwnTrainingVersionId;

    DECLARE @Questions INT = 0, @Right INT = 0;
    IF @Quiz IS NOT NULL
    BEGIN
        SELECT @Questions = COUNT(*),
               @Right = SUM(CASE WHEN TRY_CAST(JSON_VALUE(@AnswersJson, CONCAT('$[', q.[key], ']')) AS INT)
                                      = TRY_CAST(JSON_VALUE(q.[value], '$.right') AS INT) THEN 1 ELSE 0 END)
        FROM OPENJSON(@Quiz) q;
        SET @Right = ISNULL(@Right, 0);
    END;

    IF @Right < @Questions
    BEGIN
        UPDATE [tenant].[TrainingAssignment] SET [FirstTryRight] = @Right
        WHERE [TenantId] = @TenantId AND [TrainingAssignmentId] = @AssignmentId AND [FirstTryRight] IS NULL;
        COMMIT TRANSACTION;
        SELECT 'wrong' AS [Result], CAST(NULL AS INT) AS [TrainingCompletionId];
        RETURN;
    END;

    -- After the quiz, so a first try without the name still counts as the first try.
    IF @TypedName IS NULL OR @TypedName = N''
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50023, N'NAME_REQUIRED', 1;
    END;

    DECLARE @QuizJson NVARCHAR(4000) = CASE WHEN @Questions > 0 THEN
        CONCAT(N'{"questions":', @Questions, N',"firstTryRight":', ISNULL(@FirstTry, @Questions), N',"answers":', @AnswersJson, N'}') END;

    INSERT INTO [tenant].[TrainingCompletion]
        ([TenantId], [EmployeeId], [OwnTrainingVersionId], [SigningTokenId], [OpenedUtc], [CompletedUtc], [TypedName], [NameEntry],
         [Culture], [ContentHash], [QuizJson], [IpAddress], [UserAgent])
    VALUES (@TenantId, @EmployeeId, @OwnTrainingVersionId, @SigningTokenId, @OpenedUtc, @Now, LEFT(@TypedName, 200),
            CASE WHEN @NameEntry IN ('typed', 'kept') THEN @NameEntry END, @Culture, @ContentHash, @QuizJson, @IpAddress, LEFT(@UserAgent, 500));
    DECLARE @CompletionId INT = CAST(SCOPE_IDENTITY() AS INT);

    -- The training record: status, expiry reminders, the dashboard, the binder and the export read it as any other.
    DECLARE @Today DATE = [rules].[fn_Today]();
    INSERT INTO [tenant].[TrainingRecord] ([TenantId], [EmployeeId], [TrainingCode], [CompletedOn], [ExpiresOn], [Provider], [RecordedByUserId], [TrainingCompletionId])
    SELECT @TenantId, @EmployeeId, CONCAT('own-', o.[OwnTrainingId]), @Today,
           CASE WHEN o.[ValidMonths] IS NULL THEN NULL ELSE DATEADD(MONTH, o.[ValidMonths], @Today) END,
           LEFT(t.[LegalName], 200), a.[AssignedByUserId], @CompletionId
    FROM [tenant].[OwnTraining] o
    JOIN [tenant].[Tenant] t ON t.[TenantId] = o.[TenantId]
    JOIN [tenant].[TrainingAssignment] a ON a.[TenantId] = o.[TenantId] AND a.[TrainingAssignmentId] = @AssignmentId
    WHERE o.[TenantId] = @TenantId AND o.[OwnTrainingId] = @OwnTrainingId;

    IF NOT EXISTS (SELECT 1 FROM [tenant].[fn_PendingSignatures](@TenantId) WHERE [EmployeeId] = @EmployeeId)
       AND NOT EXISTS (SELECT 1 FROM [tenant].[fn_PendingTrainings](@TenantId) WHERE [EmployeeId] = @EmployeeId)
        UPDATE [auth].[SigningToken] SET [UsedUtc] = @Now WHERE [SigningTokenId] = @SigningTokenId;

    DECLARE @JurisdictionCode CHAR(2) = (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId);
    EXEC [ops].[Usage_Count] @EventCode = 'training.completed', @JurisdictionCode = @JurisdictionCode, @Detail = 'own';

    DECLARE @LogDetail NVARCHAR(400) =
        (SELECT CONCAT(N'own-', @OwnTrainingId, N' v', @OwnTrainingVersionId, N' ', @Culture, N' ' + s.[Channel], N' ',
                       LOWER(CONVERT(CHAR(64), @ContentHash, 2)))
         FROM [auth].[SigningToken] s WHERE s.[SigningTokenId] = @SigningTokenId);
    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'training.completed', @ActorEmployeeId = @EmployeeId,
        @SubjectKind = 'own_training', @SubjectId = @OwnTrainingId, @EmployeeId = @EmployeeId, @Detail = @LogDetail;

    COMMIT TRANSACTION;

    SELECT 'done' AS [Result], @CompletionId AS [TrainingCompletionId];
END;
