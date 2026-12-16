-- The file of a subcontractor document of this business, to download (roadmap #101). No row when there is none.
CREATE PROCEDURE [tenant].[ContractorDocument_GetFile]
    @TenantId                INT,
    @ContractorDocumentId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [FileKey], [FileName], [ContentType]
    FROM [tenant].[ContractorDocument]
    WHERE [TenantId] = @TenantId AND [ContractorDocumentId] = @ContractorDocumentId
      AND [RemovedUtc] IS NULL AND [FileKey] IS NOT NULL;
END;
