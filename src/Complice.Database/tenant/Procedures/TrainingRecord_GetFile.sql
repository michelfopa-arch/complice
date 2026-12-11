-- The certificate of a training record of this business, to download. No row when there is none.
CREATE PROCEDURE [tenant].[TrainingRecord_GetFile]
    @TenantId         INT,
    @TrainingRecordId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [FileKey], [FileName], [ContentType]
    FROM [tenant].[TrainingRecord]
    WHERE [TenantId] = @TenantId AND [TrainingRecordId] = @TrainingRecordId
      AND [RemovedUtc] IS NULL AND [FileKey] IS NOT NULL;
END;
