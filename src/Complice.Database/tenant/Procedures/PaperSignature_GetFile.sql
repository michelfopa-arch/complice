-- The scanned or photographed signed sheet of a paper signature of this business, to download. No row when there is none.
CREATE PROCEDURE [tenant].[PaperSignature_GetFile]
    @TenantId         INT,
    @PaperSignatureId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [FileKey], [FileName], [ContentType]
    FROM [tenant].[PaperSignature]
    WHERE [TenantId] = @TenantId AND [PaperSignatureId] = @PaperSignatureId
      AND [RemovedUtc] IS NULL AND [FileKey] IS NOT NULL;
END;
