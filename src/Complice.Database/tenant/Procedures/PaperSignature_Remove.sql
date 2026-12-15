-- Marks a paper signature recorded by mistake as removed (QA-002): it stops counting, the row stays as history
-- (who removed it and when). @WholeSheet = 1 (roadmap #87): every record made from the same combined sign-off sheet
-- (same SheetId) is removed with it. Writes one 'paper.removed' journal entry per record removed, with the fingerprint
-- of the removal (roadmap #93). Returns the number of records removed: 0 when it does not exist or was already removed.
CREATE PROCEDURE [tenant].[PaperSignature_Remove]
    @TenantId         INT,
    @ActorUserId      INT,
    @PaperSignatureId INT,
    @WholeSheet       BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Removed TABLE ([PaperSignatureId] INT PRIMARY KEY, [EmployeeId] INT);

    BEGIN TRANSACTION;

    DECLARE @SheetId UNIQUEIDENTIFIER =
        (SELECT [SheetId] FROM [tenant].[PaperSignature]
         WHERE [TenantId] = @TenantId AND [PaperSignatureId] = @PaperSignatureId AND [RemovedUtc] IS NULL AND @WholeSheet = 1);

    UPDATE [tenant].[PaperSignature]
    SET [RemovedUtc] = SYSUTCDATETIME(), [RemovedByUserId] = @ActorUserId
    OUTPUT inserted.[PaperSignatureId], inserted.[EmployeeId] INTO @Removed
    WHERE [TenantId] = @TenantId AND [RemovedUtc] IS NULL
      AND ([PaperSignatureId] = @PaperSignatureId OR ([SheetId] = @SheetId AND @SheetId IS NOT NULL));

    DECLARE @Id INT, @EmployeeId INT;
    DECLARE removed CURSOR LOCAL FAST_FORWARD FOR SELECT [PaperSignatureId], [EmployeeId] FROM @Removed ORDER BY [PaperSignatureId];
    OPEN removed;
    FETCH NEXT FROM removed INTO @Id, @EmployeeId;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'paper.removed', @ActorUserId = @ActorUserId,
            @SubjectKind = 'paper_signature', @SubjectId = @Id, @EmployeeId = @EmployeeId,
            @RecordKind = 'paper_removal', @RecordId = @Id;
        FETCH NEXT FROM removed INTO @Id, @EmployeeId;
    END;
    CLOSE removed;
    DEALLOCATE removed;

    COMMIT TRANSACTION;

    SELECT CAST(COUNT(*) AS INT) AS [Removed] FROM @Removed;
END;
