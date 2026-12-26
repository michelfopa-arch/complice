-- A person opens an imported training through their link (roadmap #39): the PDF, the play button or the outside video
-- link. Runs on a connection for the token's business. The token must be within its date and belong to this business;
-- the version must be the one this person has to take now (tenant.fn_PendingTrainings), or one they finished.
-- For the version to take, records the first open on the assignment (OpenedVersionId, OpenedUtc): a newer version
-- opened starts the quiz count again. For a version finished, nothing is recorded (the file can be seen again).
-- Returns the version's content (no row when the token, the person or the version does not qualify).
CREATE PROCEDURE [tenant].[SigningTraining_Open]
    @TenantId             INT,
    @TokenHash            BINARY(32),
    @OwnTrainingVersionId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @EmployeeId INT =
        (SELECT s.[EmployeeId] FROM [auth].[SigningToken] s
         JOIN [tenant].[Employee] e ON e.[TenantId] = s.[TenantId] AND e.[EmployeeId] = s.[EmployeeId] AND e.[IsArchived] = 0
         JOIN [tenant].[Tenant] t ON t.[TenantId] = s.[TenantId] AND t.[IsArchived] = 0
         WHERE s.[TokenHash] = @TokenHash AND s.[TenantId] = @TenantId AND s.[AdoptedPolicyId] IS NULL AND s.[ExpiresUtc] > @Now);
    IF @EmployeeId IS NULL RETURN;

    DECLARE @AssignmentId INT =
        (SELECT p.[TrainingAssignmentId] FROM [tenant].[fn_PendingTrainings](@TenantId) p
         WHERE p.[EmployeeId] = @EmployeeId AND p.[OwnTrainingVersionId] = @OwnTrainingVersionId);
    DECLARE @Done BIT = CASE WHEN EXISTS (SELECT 1 FROM [tenant].[TrainingCompletion]
                                          WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId
                                            AND [OwnTrainingVersionId] = @OwnTrainingVersionId) THEN 1 ELSE 0 END;
    IF @AssignmentId IS NULL AND @Done = 0 RETURN;

    IF @AssignmentId IS NOT NULL
        UPDATE [tenant].[TrainingAssignment]
        SET [OpenedVersionId] = @OwnTrainingVersionId, [OpenedUtc] = @Now, [FirstTryRight] = NULL
        WHERE [TenantId] = @TenantId AND [TrainingAssignmentId] = @AssignmentId
          AND ([OpenedVersionId] IS NULL OR [OpenedVersionId] <> @OwnTrainingVersionId);

    SELECT [Kind], [FileKey], [FileName], [FileSha256], [VideoUrl], [VideoHost]
    FROM [tenant].[OwnTrainingVersion]
    WHERE [TenantId] = @TenantId AND [OwnTrainingVersionId] = @OwnTrainingVersionId;
END;
