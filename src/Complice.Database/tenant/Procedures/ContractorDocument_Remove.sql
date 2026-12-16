-- Marks a subcontractor document entered by mistake as removed (roadmap #101). The row stays as history; the journal
-- gets a 'contractor.document_removed' entry. Returns 1 when a document was removed, 0 when it does not exist or was
-- already removed.
CREATE PROCEDURE [tenant].[ContractorDocument_Remove]
    @TenantId                INT,
    @ActorUserId             INT,
    @ContractorDocumentId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @Removed TABLE ([ContractorId] INT, [DocTypeCode] VARCHAR(30));
    UPDATE [tenant].[ContractorDocument]
    SET [RemovedUtc] = SYSUTCDATETIME(), [RemovedByUserId] = @ActorUserId
    OUTPUT inserted.[ContractorId], inserted.[DocTypeCode] INTO @Removed
    WHERE [TenantId] = @TenantId AND [ContractorDocumentId] = @ContractorDocumentId AND [RemovedUtc] IS NULL;

    DECLARE @ContractorId INT, @Code VARCHAR(30);
    SELECT @ContractorId = [ContractorId], @Code = [DocTypeCode] FROM @Removed;
    IF @ContractorId IS NOT NULL
    BEGIN
        EXEC [tenant].[ContractorReminder_Sync] @TenantId = @TenantId, @ContractorId = @ContractorId;
        DECLARE @Detail NVARCHAR(400) = CONVERT(NVARCHAR(400), @Code);
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'contractor.document_removed', @ActorUserId = @ActorUserId,
            @SubjectKind = 'contractor_document', @SubjectId = @ContractorDocumentId, @Detail = @Detail;
    END;

    COMMIT TRANSACTION;

    SELECT CAST(CASE WHEN @ContractorId IS NULL THEN 0 ELSE 1 END AS INT) AS [Removed];
END;
