-- Marks a paper signature recorded by mistake as removed (QA-002): it stops counting, the row stays as history
-- (who removed it and when). Returns 1 when a record was removed, 0 when it does not exist or was already removed.
CREATE PROCEDURE [tenant].[PaperSignature_Remove]
    @TenantId         INT,
    @ActorUserId      INT,
    @PaperSignatureId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [tenant].[PaperSignature]
    SET [RemovedUtc] = SYSUTCDATETIME(), [RemovedByUserId] = @ActorUserId
    WHERE [TenantId] = @TenantId AND [PaperSignatureId] = @PaperSignatureId AND [RemovedUtc] IS NULL;

    SELECT CAST(@@ROWCOUNT AS INT) AS [Removed];
END;
