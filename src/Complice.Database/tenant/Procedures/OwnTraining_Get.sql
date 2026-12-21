-- One imported training (roadmap #39) for its page: result 1, the training with its latest version (no row when it is
-- unknown to this business or removed); result 2, every active employee with where they stand: done (their latest
-- completion of this training since it was sent: when, the name typed, the quiz), sent (AssignedUtc), or neither.
CREATE PROCEDURE [tenant].[OwnTraining_Get]
    @TenantId      INT,
    @OwnTrainingId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT o.[OwnTrainingId], o.[ValidMonths], v.[OwnTrainingVersionId], v.[Title], v.[Culture], v.[Kind], v.[FileKey], v.[FileName],
           v.[FileSha256], v.[FileBytes], v.[PageCount], v.[VideoUrl], v.[VideoHost], v.[QuizJson], v.[ContentHash], v.[CreatedUtc] AS [VersionUtc]
    FROM [tenant].[OwnTraining] o
    CROSS APPLY (SELECT TOP (1) x.* FROM [tenant].[OwnTrainingVersion] x
                 WHERE x.[TenantId] = o.[TenantId] AND x.[OwnTrainingId] = o.[OwnTrainingId]
                 ORDER BY x.[OwnTrainingVersionId] DESC) v
    WHERE o.[TenantId] = @TenantId AND o.[OwnTrainingId] = @OwnTrainingId AND o.[RemovedUtc] IS NULL;

    SELECT e.[EmployeeId], e.[FullName], e.[Email], a.[AssignedUtc],
           c.[CompletedUtc], c.[TypedName], c.[QuizJson] AS [CompletionQuizJson], c.[OwnTrainingVersionId] AS [CompletedVersionId]
    FROM [tenant].[Employee] e
    LEFT JOIN [tenant].[TrainingAssignment] a
      ON a.[TenantId] = e.[TenantId] AND a.[EmployeeId] = e.[EmployeeId] AND a.[OwnTrainingId] = @OwnTrainingId AND a.[WithdrawnUtc] IS NULL
    OUTER APPLY (SELECT TOP (1) k.* FROM [tenant].[TrainingCompletion] k
                 JOIN [tenant].[OwnTrainingVersion] kv ON kv.[OwnTrainingVersionId] = k.[OwnTrainingVersionId]
                 WHERE k.[TenantId] = @TenantId AND k.[EmployeeId] = e.[EmployeeId] AND kv.[OwnTrainingId] = @OwnTrainingId
                   AND a.[AssignedUtc] IS NOT NULL AND k.[CompletedUtc] >= a.[AssignedUtc]
                 ORDER BY k.[TrainingCompletionId] DESC) c
    WHERE e.[TenantId] = @TenantId AND e.[IsArchived] = 0
      AND EXISTS (SELECT 1 FROM [tenant].[OwnTraining] o WHERE o.[TenantId] = @TenantId AND o.[OwnTrainingId] = @OwnTrainingId AND o.[RemovedUtc] IS NULL)
    ORDER BY e.[FullName], e.[EmployeeId];
END;
