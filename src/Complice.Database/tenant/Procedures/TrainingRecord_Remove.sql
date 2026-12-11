-- Marks a training record entered by mistake as removed. The row stays as history.
-- Returns 1 when a record was removed, 0 when it does not exist or was already removed.
CREATE PROCEDURE [tenant].[TrainingRecord_Remove]
    @TenantId         INT,
    @ActorUserId      INT,
    @TrainingRecordId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [tenant].[TrainingRecord]
    SET [RemovedUtc] = SYSUTCDATETIME(), [RemovedByUserId] = @ActorUserId
    WHERE [TenantId] = @TenantId AND [TrainingRecordId] = @TrainingRecordId AND [RemovedUtc] IS NULL;

    SELECT CAST(@@ROWCOUNT AS INT) AS [Removed];
END;
