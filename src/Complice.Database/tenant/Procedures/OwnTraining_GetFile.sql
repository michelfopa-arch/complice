-- The file of one version of an imported training (roadmap #39), for the owner: any version of this business, removed
-- trainings included (their files are proof). No row for another business's version or a video.
CREATE PROCEDURE [tenant].[OwnTraining_GetFile]
    @TenantId             INT,
    @OwnTrainingVersionId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [FileKey], [FileName], [FileSha256]
    FROM [tenant].[OwnTrainingVersion]
    WHERE [TenantId] = @TenantId AND [OwnTrainingVersionId] = @OwnTrainingVersionId AND [Kind] = 'pdf';
END;
