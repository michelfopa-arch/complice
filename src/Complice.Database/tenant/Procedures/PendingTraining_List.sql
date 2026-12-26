-- Every imported training someone still has to take (roadmap #39, tenant.fn_PendingTrainings), with the title and
-- size of the version to take, for the emails of the per-person link (one email lists policies and trainings).
CREATE PROCEDURE [tenant].[PendingTraining_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT p.[EmployeeId], p.[OwnTrainingId], v.[Title], v.[Kind], v.[PageCount],
           CAST(CASE WHEN v.[QuizJson] IS NULL THEN 0 ELSE 1 END AS BIT) AS [HasQuiz]
    FROM [tenant].[fn_PendingTrainings](@TenantId) p
    JOIN [tenant].[OwnTrainingVersion] v ON v.[TenantId] = @TenantId AND v.[OwnTrainingVersionId] = p.[OwnTrainingVersionId]
    ORDER BY p.[EmployeeId], p.[OwnTrainingId];
END;
