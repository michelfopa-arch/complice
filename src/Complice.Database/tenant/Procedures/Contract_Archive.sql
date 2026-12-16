-- Archives a contract (roadmap #102): it leaves the list and its open links stop working; every row stays as history.
-- Returns 1 when archived now, 0 when unknown or already archived.
CREATE PROCEDURE [tenant].[Contract_Archive]
    @TenantId    INT,
    @ActorUserId INT,
    @ContractId  INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE [tenant].[Contract] SET [ArchivedUtc] = SYSUTCDATETIME(), [ArchivedByUserId] = @ActorUserId
    WHERE [TenantId] = @TenantId AND [ContractId] = @ContractId AND [ArchivedUtc] IS NULL;
    DECLARE @Archived INT = @@ROWCOUNT;

    IF @Archived = 1
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'contract.archived', @ActorUserId = @ActorUserId,
            @SubjectKind = 'contract', @SubjectId = @ContractId;

    COMMIT TRANSACTION;

    SELECT @Archived AS [Archived];
END;
