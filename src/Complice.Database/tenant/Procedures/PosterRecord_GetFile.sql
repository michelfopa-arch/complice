-- The photo of a poster record of this business, to download. No row when there is none.
CREATE PROCEDURE [tenant].[PosterRecord_GetFile]
    @TenantId       INT,
    @PosterRecordId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [FileKey], [FileName], [ContentType]
    FROM [tenant].[PosterRecord]
    WHERE [TenantId] = @TenantId AND [PosterRecordId] = @PosterRecordId AND [FileKey] IS NOT NULL;
END;
