-- Records that several employees completed the same training on the same day (roadmap #95: pick the course, tick
-- everyone who attended). One tenant.TrainingRecord row per person, all or nothing, and one 'training.recorded'
-- journal entry per row (roadmap #93) in the same transaction.
-- @EmployeeIdsJson: [3, 7, 9], the people ticked; duplicates count once. Each must be an active employee of this business.
-- @ExpiresOn NULL: the course's validity (ValidMonths) is applied, if it has one.
-- @TrainingCode: a course of the province (rules.TrainingCourse) or one of this business's own trainings, 'own-{id}' (roadmap #39).
-- Returns the new TrainingRecordIds, one row each, in the order they were inserted.
-- Errors: 50031 COMPLETED_DATE_INVALID, 50070 TRAINING_INVALID (unknown course, nobody ticked, or an employee unknown
-- to this business or archived), 50071 EXPIRY_INVALID, 50060 PLAN_REQUIRED (training records are a paid feature).
CREATE PROCEDURE [tenant].[TrainingRecord_AddMany]
    @TenantId        INT,
    @ActorUserId     INT,
    @EmployeeIdsJson NVARCHAR(MAX),
    @TrainingCode    VARCHAR(40),
    @CompletedOn     DATE,
    @ExpiresOn       DATE          = NULL,
    @Provider        NVARCHAR(200) = NULL,
    @FileKey         NVARCHAR(400) = NULL,
    @FileName        NVARCHAR(200) = NULL,
    @ContentType     VARCHAR(100)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @CompletedOn IS NULL OR @CompletedOn > [rules].[fn_Today]() OR @CompletedOn < '1980-01-01'
        THROW 50031, N'COMPLETED_DATE_INVALID', 1;

    DECLARE @Asked TABLE ([EmployeeId] INT PRIMARY KEY);
    IF ISJSON(@EmployeeIdsJson) = 1
        INSERT INTO @Asked
        SELECT DISTINCT TRY_CAST([value] AS INT) FROM OPENJSON(@EmployeeIdsJson)
        WHERE TRY_CAST([value] AS INT) IS NOT NULL;

    DECLARE @ValidMonths INT, @Found BIT = 0;
    SELECT @ValidMonths = c.[ValidMonths], @Found = 1
    FROM [tenant].[Tenant] t
    JOIN [rules].[TrainingCourse] c ON c.[JurisdictionCode] = t.[JurisdictionCode] AND c.[TrainingCode] = @TrainingCode
    WHERE t.[TenantId] = @TenantId AND t.[IsArchived] = 0;

    -- Roadmap #39: a training this business imported ('own-{OwnTrainingId}', not removed), given in person. Never
    -- another business's.
    IF @Found = 0 AND @TrainingCode LIKE 'own-%'
        SELECT @ValidMonths = o.[ValidMonths], @Found = 1
        FROM [tenant].[OwnTraining] o
        JOIN [tenant].[Tenant] t ON t.[TenantId] = o.[TenantId] AND t.[IsArchived] = 0
        WHERE o.[TenantId] = @TenantId AND o.[RemovedUtc] IS NULL
          AND o.[OwnTrainingId] = TRY_CAST(SUBSTRING(@TrainingCode, 5, 36) AS INT);

    IF @Found = 0
       OR NOT EXISTS (SELECT 1 FROM @Asked)
       OR EXISTS (SELECT 1 FROM @Asked a
                  WHERE NOT EXISTS (SELECT 1 FROM [tenant].[Employee] e
                                    WHERE e.[TenantId] = @TenantId AND e.[EmployeeId] = a.[EmployeeId] AND e.[IsArchived] = 0))
        THROW 50070, N'TRAINING_INVALID', 1;

    IF @ExpiresOn IS NULL AND @ValidMonths IS NOT NULL
        SET @ExpiresOn = DATEADD(MONTH, @ValidMonths, @CompletedOn);
    IF @ExpiresOn IS NOT NULL AND @ExpiresOn <= @CompletedOn
        THROW 50071, N'EXPIRY_INVALID', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    SET @Provider = NULLIF(LTRIM(RTRIM(@Provider)), N'');
    DECLARE @Added TABLE ([TrainingRecordId] INT PRIMARY KEY, [EmployeeId] INT);
    DECLARE @LogDetail NVARCHAR(400) = CONCAT(@TrainingCode, N' ', CONVERT(CHAR(10), @CompletedOn, 23));

    BEGIN TRANSACTION;

    INSERT INTO [tenant].[TrainingRecord]
        ([TenantId], [EmployeeId], [TrainingCode], [CompletedOn], [ExpiresOn], [Provider], [FileKey], [FileName], [ContentType], [RecordedByUserId])
    OUTPUT inserted.[TrainingRecordId], inserted.[EmployeeId] INTO @Added ([TrainingRecordId], [EmployeeId])
    SELECT @TenantId, [EmployeeId], @TrainingCode, @CompletedOn, @ExpiresOn, @Provider,
           @FileKey, CASE WHEN @FileKey IS NULL THEN NULL ELSE @FileName END, CASE WHEN @FileKey IS NULL THEN NULL ELSE @ContentType END,
           @ActorUserId
    FROM @Asked
    ORDER BY [EmployeeId];

    -- Roadmap #93: one journal entry per person recorded, in the order of the records.
    DECLARE @TrainingRecordId INT, @EmployeeId INT;
    DECLARE records CURSOR LOCAL FAST_FORWARD FOR SELECT [TrainingRecordId], [EmployeeId] FROM @Added ORDER BY [TrainingRecordId];
    OPEN records;
    FETCH NEXT FROM records INTO @TrainingRecordId, @EmployeeId;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'training.recorded', @ActorUserId = @ActorUserId,
            @SubjectKind = 'training_record', @SubjectId = @TrainingRecordId, @EmployeeId = @EmployeeId, @Detail = @LogDetail;
        FETCH NEXT FROM records INTO @TrainingRecordId, @EmployeeId;
    END;
    CLOSE records;
    DEALLOCATE records;

    COMMIT TRANSACTION;

    SELECT [TrainingRecordId] FROM @Added ORDER BY [TrainingRecordId];
END;
