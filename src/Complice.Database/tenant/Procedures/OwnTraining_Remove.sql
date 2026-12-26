-- Removes an imported training from the list (roadmap #39): RemovedUtc set once, its pending assignments withdrawn.
-- Versions, files and completions stay: they are proof, and go only with the business's data (tenant.Tenant_Purge).
-- One 'training.withdrawn' journal entry. Returns 1 when removed, 0 when there was nothing to remove.
CREATE PROCEDURE [tenant].[OwnTraining_Remove]
    @TenantId      INT,
    @ActorUserId   INT,
    @OwnTrainingId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    BEGIN TRANSACTION;

    UPDATE [tenant].[OwnTraining] SET [RemovedUtc] = @Now, [RemovedByUserId] = @ActorUserId
    WHERE [TenantId] = @TenantId AND [OwnTrainingId] = @OwnTrainingId AND [RemovedUtc] IS NULL;
    IF @@ROWCOUNT = 0
    BEGIN
        COMMIT TRANSACTION;
        SELECT 0 AS [Removed];
        RETURN;
    END;

    UPDATE [tenant].[TrainingAssignment] SET [WithdrawnUtc] = @Now
    WHERE [TenantId] = @TenantId AND [OwnTrainingId] = @OwnTrainingId AND [WithdrawnUtc] IS NULL;
    DECLARE @LogDetail NVARCHAR(400) = CONCAT(N'own-', @OwnTrainingId, N' ', @@ROWCOUNT);

    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'training.withdrawn', @ActorUserId = @ActorUserId,
        @SubjectKind = 'own_training', @SubjectId = @OwnTrainingId, @Detail = @LogDetail;

    COMMIT TRANSACTION;
    SELECT 1 AS [Removed];
END;
