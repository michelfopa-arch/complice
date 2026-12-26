-- The business's imported trainings not removed (roadmap #39), oldest first, each with its latest version and how many
-- active people it was sent to (Assigned) and how many of them finished it since (Done).
CREATE PROCEDURE [tenant].[OwnTraining_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT o.[OwnTrainingId], o.[ValidMonths], v.[OwnTrainingVersionId], v.[Title], v.[Culture], v.[Kind], v.[FileName], v.[PageCount],
           v.[VideoUrl], v.[VideoHost], CAST(CASE WHEN v.[QuizJson] IS NULL THEN 0 ELSE 1 END AS BIT) AS [HasQuiz], v.[CreatedUtc] AS [VersionUtc],
           (SELECT COUNT(*) FROM [tenant].[TrainingAssignment] a
            JOIN [tenant].[Employee] e ON e.[TenantId] = a.[TenantId] AND e.[EmployeeId] = a.[EmployeeId] AND e.[IsArchived] = 0
            WHERE a.[TenantId] = @TenantId AND a.[OwnTrainingId] = o.[OwnTrainingId] AND a.[WithdrawnUtc] IS NULL) AS [Assigned],
           (SELECT COUNT(*) FROM [tenant].[TrainingAssignment] a
            JOIN [tenant].[Employee] e ON e.[TenantId] = a.[TenantId] AND e.[EmployeeId] = a.[EmployeeId] AND e.[IsArchived] = 0
            WHERE a.[TenantId] = @TenantId AND a.[OwnTrainingId] = o.[OwnTrainingId] AND a.[WithdrawnUtc] IS NULL
              AND NOT EXISTS (SELECT 1 FROM [tenant].[fn_PendingTrainings](@TenantId) p
                              WHERE p.[TrainingAssignmentId] = a.[TrainingAssignmentId])) AS [Done]
    FROM [tenant].[OwnTraining] o
    CROSS APPLY (SELECT TOP (1) x.* FROM [tenant].[OwnTrainingVersion] x
                 WHERE x.[TenantId] = o.[TenantId] AND x.[OwnTrainingId] = o.[OwnTrainingId]
                 ORDER BY x.[OwnTrainingVersionId] DESC) v
    WHERE o.[TenantId] = @TenantId AND o.[RemovedUtc] IS NULL
    ORDER BY o.[OwnTrainingId];
END;
