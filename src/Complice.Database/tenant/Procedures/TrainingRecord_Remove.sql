-- Marks a training record entered by mistake as removed. The row stays as history, and a 'training.removed' entry
-- goes in the journal (roadmap #93) in the same transaction.
-- Returns 1 when a record was removed, 0 when it does not exist or was already removed.
CREATE PROCEDURE [tenant].[TrainingRecord_Remove]
    @TenantId         INT,
    @ActorUserId      INT,
    @TrainingRecordId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Removed TABLE ([EmployeeId] INT, [TrainingCode] VARCHAR(40), [CompletedOn] DATE);

    BEGIN TRANSACTION;

    UPDATE [tenant].[TrainingRecord]
    SET [RemovedUtc] = SYSUTCDATETIME(), [RemovedByUserId] = @ActorUserId
    OUTPUT inserted.[EmployeeId], inserted.[TrainingCode], inserted.[CompletedOn] INTO @Removed
    WHERE [TenantId] = @TenantId AND [TrainingRecordId] = @TrainingRecordId AND [RemovedUtc] IS NULL;

    IF EXISTS (SELECT 1 FROM @Removed)
    BEGIN
        DECLARE @EmployeeId INT, @LogDetail NVARCHAR(400);
        SELECT @EmployeeId = [EmployeeId], @LogDetail = CONCAT([TrainingCode], N' ', CONVERT(CHAR(10), [CompletedOn], 23)) FROM @Removed;
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'training.removed', @ActorUserId = @ActorUserId,
            @SubjectKind = 'training_record', @SubjectId = @TrainingRecordId, @EmployeeId = @EmployeeId, @Detail = @LogDetail;
    END;

    COMMIT TRANSACTION;

    SELECT CAST((SELECT COUNT(*) FROM @Removed) AS INT) AS [Removed];
END;
