-- Marks a paper signature recorded by mistake as removed (QA-002): it stops counting, the row stays as history
-- (who removed it and when). @WholeSheet = 1 (roadmap #87): every record made from the same combined sign-off sheet
-- (same SheetId) is removed with it. Returns the number of records removed: 0 when it does not exist or was already
-- removed.
CREATE PROCEDURE [tenant].[PaperSignature_Remove]
    @TenantId         INT,
    @ActorUserId      INT,
    @PaperSignatureId INT,
    @WholeSheet       BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SheetId UNIQUEIDENTIFIER =
        (SELECT [SheetId] FROM [tenant].[PaperSignature]
         WHERE [TenantId] = @TenantId AND [PaperSignatureId] = @PaperSignatureId AND [RemovedUtc] IS NULL AND @WholeSheet = 1);

    UPDATE [tenant].[PaperSignature]
    SET [RemovedUtc] = SYSUTCDATETIME(), [RemovedByUserId] = @ActorUserId
    WHERE [TenantId] = @TenantId AND [RemovedUtc] IS NULL
      AND ([PaperSignatureId] = @PaperSignatureId OR ([SheetId] = @SheetId AND @SheetId IS NOT NULL));

    SELECT CAST(@@ROWCOUNT AS INT) AS [Removed];
END;
