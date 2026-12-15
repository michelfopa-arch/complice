-- The scanned or photographed signed sheet of a paper signature of this business, to download. No row when there is none.
-- FileHash (roadmap #93): the SHA-256 of the scan as uploaded, NULL for records made before.
CREATE PROCEDURE [tenant].[PaperSignature_GetFile]
    @TenantId         INT,
    @PaperSignatureId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [FileKey], [FileName], [ContentType], [FileHash]
    FROM [tenant].[PaperSignature]
    WHERE [TenantId] = @TenantId AND [PaperSignatureId] = @PaperSignatureId
      AND [RemovedUtc] IS NULL AND [FileKey] IS NOT NULL;
END;
