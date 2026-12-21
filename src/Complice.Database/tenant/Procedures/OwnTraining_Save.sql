-- Saves a training the owner imports (roadmap #39): a new one (@OwnTrainingId NULL) or a change to one. The content is
-- insert-only: when @ContentHash differs from the latest version's, a new tenant.OwnTrainingVersion row is added (people
-- still to take it get the new one; people who finished keep their proof on the old one). The validity (@ValidMonths) is
-- a setting, changed in place. The app checks the file (PDF, 10 MB), the link and the quiz before calling.
-- Journal: 'training.imported' for a new training, 'training.changed' when the content or the validity changes; the
-- detail names the version and its fingerprint.
-- Returns OwnTrainingId, OwnTrainingVersionId (the latest) and Changed (1 when a version was added).
-- Errors: 50060 PLAN_REQUIRED, 50190 OWN_TRAINING_LIMIT (50 trainings), 50191 OWN_TRAINING_NOT_FOUND.
CREATE PROCEDURE [tenant].[OwnTraining_Save]
    @TenantId      INT,
    @ActorUserId   INT,
    @OwnTrainingId INT            = NULL,
    @Title         NVARCHAR(200),
    @Culture       CHAR(2),
    @Kind          VARCHAR(5),
    @FileKey       NVARCHAR(400)  = NULL,
    @FileName      NVARCHAR(200)  = NULL,
    @FileSha256    BINARY(32)     = NULL,
    @FileBytes     INT            = NULL,
    @PageCount     INT            = NULL,
    @VideoUrl      NVARCHAR(500)  = NULL,
    @VideoHost     VARCHAR(10)    = NULL,
    @QuizJson      NVARCHAR(4000) = NULL,
    @ContentHash   BINARY(32),
    @ValidMonths   INT            = NULL,
    @MaxTrainings  INT            = 50
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    SET @Title = LTRIM(RTRIM(@Title));

    BEGIN TRANSACTION;
    DECLARE @LockName NVARCHAR(255) = CONCAT(N'tenant.OwnTraining_Save:', @TenantId);
    EXEC sp_getapplock @Resource = @LockName, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;

    DECLARE @IsNew BIT = CASE WHEN @OwnTrainingId IS NULL THEN 1 ELSE 0 END;
    DECLARE @OldMonths INT, @Found BIT = 0;

    IF @IsNew = 1
    BEGIN
        IF (SELECT COUNT(*) FROM [tenant].[OwnTraining] WHERE [TenantId] = @TenantId AND [RemovedUtc] IS NULL) >= @MaxTrainings
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50190, N'OWN_TRAINING_LIMIT', 1;
        END;
        INSERT INTO [tenant].[OwnTraining] ([TenantId], [ValidMonths], [CreatedByUserId]) VALUES (@TenantId, @ValidMonths, @ActorUserId);
        SET @OwnTrainingId = CAST(SCOPE_IDENTITY() AS INT);
    END
    ELSE
    BEGIN
        SELECT @OldMonths = [ValidMonths], @Found = 1 FROM [tenant].[OwnTraining] WITH (UPDLOCK)
        WHERE [TenantId] = @TenantId AND [OwnTrainingId] = @OwnTrainingId AND [RemovedUtc] IS NULL;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50191, N'OWN_TRAINING_NOT_FOUND', 1;
        END;
        IF ISNULL(@OldMonths, -1) <> ISNULL(@ValidMonths, -1)
            UPDATE [tenant].[OwnTraining] SET [ValidMonths] = @ValidMonths WHERE [TenantId] = @TenantId AND [OwnTrainingId] = @OwnTrainingId;
    END;

    DECLARE @LatestId INT, @LatestHash BINARY(32);
    SELECT TOP (1) @LatestId = [OwnTrainingVersionId], @LatestHash = [ContentHash]
    FROM [tenant].[OwnTrainingVersion] WHERE [TenantId] = @TenantId AND [OwnTrainingId] = @OwnTrainingId
    ORDER BY [OwnTrainingVersionId] DESC;

    DECLARE @Changed BIT = 0;
    IF @LatestId IS NULL OR @LatestHash <> @ContentHash
    BEGIN
        INSERT INTO [tenant].[OwnTrainingVersion]
            ([TenantId], [OwnTrainingId], [Title], [Culture], [Kind], [FileKey], [FileName], [FileSha256], [FileBytes], [PageCount],
             [VideoUrl], [VideoHost], [QuizJson], [ContentHash], [CreatedByUserId])
        VALUES (@TenantId, @OwnTrainingId, @Title, @Culture, @Kind,
                CASE WHEN @Kind = 'pdf' THEN @FileKey END, CASE WHEN @Kind = 'pdf' THEN @FileName END,
                CASE WHEN @Kind = 'pdf' THEN @FileSha256 END, CASE WHEN @Kind = 'pdf' THEN @FileBytes END,
                CASE WHEN @Kind = 'pdf' THEN @PageCount END,
                CASE WHEN @Kind = 'video' THEN @VideoUrl END, CASE WHEN @Kind = 'video' THEN @VideoHost END,
                NULLIF(@QuizJson, N''), @ContentHash, @ActorUserId);
        SET @LatestId = CAST(SCOPE_IDENTITY() AS INT);
        SET @Changed = 1;
    END;

    IF @IsNew = 1 OR @Changed = 1 OR ISNULL(@OldMonths, -1) <> ISNULL(@ValidMonths, -1)
    BEGIN
        DECLARE @LogDetail NVARCHAR(400) = CONCAT(N'own-', @OwnTrainingId, N' v', @LatestId, N' ', @Kind, N' ', @Culture,
            N' ', ISNULL(CAST(@ValidMonths AS NVARCHAR(10)) + N'm', N'-'), N' ', LOWER(CONVERT(CHAR(64), @ContentHash, 2)));
        DECLARE @Action VARCHAR(40) = CASE WHEN @IsNew = 1 THEN 'training.imported' ELSE 'training.changed' END;
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = @Action, @ActorUserId = @ActorUserId,
            @SubjectKind = 'own_training', @SubjectId = @OwnTrainingId, @Detail = @LogDetail;
    END;

    COMMIT TRANSACTION;

    SELECT @OwnTrainingId AS [OwnTrainingId], @LatestId AS [OwnTrainingVersionId], @Changed AS [Changed];
END;
