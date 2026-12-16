-- Takes a subcontractor off the business's list (roadmap #101). Its row and documents stay as history; its reminders
-- stop. Returns 1 when it was removed, 0 when it does not exist or was already removed.
CREATE PROCEDURE [tenant].[Contractor_Remove]
    @TenantId        INT,
    @ActorUserId     INT,
    @ContractorId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE [tenant].[Contractor]
    SET [RemovedUtc] = SYSUTCDATETIME(), [RemovedByUserId] = @ActorUserId
    WHERE [TenantId] = @TenantId AND [ContractorId] = @ContractorId AND [RemovedUtc] IS NULL;
    DECLARE @Removed INT = @@ROWCOUNT;

    IF @Removed = 1
        EXEC [tenant].[ContractorReminder_Sync] @TenantId = @TenantId, @ContractorId = @ContractorId;

    COMMIT TRANSACTION;

    SELECT @Removed AS [Removed];
END;
