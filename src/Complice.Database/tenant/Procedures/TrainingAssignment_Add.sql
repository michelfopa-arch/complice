-- Sends an imported training to the people ticked (roadmap #39): one assignment each for the active employees of this
-- business who do not already have it to take or done since it was sent (they are skipped). One 'training.assigned'
-- journal entry each. The emails go through the per-person link (tenant.SigningBundle_Send), as for policies.
-- @EmployeeIdsJson: [3, 7, 9]. Returns the EmployeeIds assigned now.
-- Errors: 50060 PLAN_REQUIRED, 50191 OWN_TRAINING_NOT_FOUND.
CREATE PROCEDURE [tenant].[TrainingAssignment_Add]
    @TenantId        INT,
    @ActorUserId     INT,
    @OwnTrainingId   INT,
    @EmployeeIdsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;
    IF NOT EXISTS (SELECT 1 FROM [tenant].[OwnTraining] WHERE [TenantId] = @TenantId AND [OwnTrainingId] = @OwnTrainingId AND [RemovedUtc] IS NULL)
        THROW 50191, N'OWN_TRAINING_NOT_FOUND', 1;

    DECLARE @Asked TABLE ([EmployeeId] INT PRIMARY KEY);
    IF ISJSON(@EmployeeIdsJson) = 1
        INSERT INTO @Asked
        SELECT DISTINCT TRY_CAST([value] AS INT) FROM OPENJSON(@EmployeeIdsJson) WHERE TRY_CAST([value] AS INT) IS NOT NULL;

    DECLARE @Added TABLE ([EmployeeId] INT PRIMARY KEY);
    DECLARE @LogDetail NVARCHAR(400) = CONCAT(N'own-', @OwnTrainingId);

    BEGIN TRANSACTION;
    DECLARE @LockName NVARCHAR(255) = CONCAT(N'tenant.TrainingAssignment_Add:', @TenantId);
    EXEC sp_getapplock @Resource = @LockName, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;

    INSERT INTO [tenant].[TrainingAssignment] ([TenantId], [OwnTrainingId], [EmployeeId], [AssignedByUserId])
    OUTPUT inserted.[EmployeeId] INTO @Added ([EmployeeId])
    SELECT @TenantId, @OwnTrainingId, k.[EmployeeId], @ActorUserId
    FROM @Asked k
    JOIN [tenant].[Employee] e ON e.[TenantId] = @TenantId AND e.[EmployeeId] = k.[EmployeeId] AND e.[IsArchived] = 0
    WHERE NOT EXISTS (SELECT 1 FROM [tenant].[TrainingAssignment] a
                      WHERE a.[TenantId] = @TenantId AND a.[OwnTrainingId] = @OwnTrainingId AND a.[EmployeeId] = k.[EmployeeId]
                        AND a.[WithdrawnUtc] IS NULL);

    DECLARE @EmployeeId INT;
    DECLARE added CURSOR LOCAL FAST_FORWARD FOR SELECT [EmployeeId] FROM @Added ORDER BY [EmployeeId];
    OPEN added;
    FETCH NEXT FROM added INTO @EmployeeId;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'training.assigned', @ActorUserId = @ActorUserId,
            @SubjectKind = 'own_training', @SubjectId = @OwnTrainingId, @EmployeeId = @EmployeeId, @Detail = @LogDetail;
        FETCH NEXT FROM added INTO @EmployeeId;
    END;
    CLOSE added;
    DEALLOCATE added;

    COMMIT TRANSACTION;

    SELECT [EmployeeId] FROM @Added ORDER BY [EmployeeId];
END;
