-- Every (employee, imported training) still to take (roadmap #39), with the version to take (the latest): active
-- employees, assignments not withdrawn, trainings not removed, and no completion of any version of that training made
-- since it was assigned (someone who finished keeps their proof when the owner changes the file: no automatic re-take,
-- design open question 2). The sibling of tenant.fn_PendingSignatures: a per-person link is used up only when both
-- are empty.
CREATE FUNCTION [tenant].[fn_PendingTrainings] (@TenantId INT)
RETURNS TABLE
AS
RETURN
    SELECT a.[EmployeeId], a.[OwnTrainingId], v.[OwnTrainingVersionId], a.[TrainingAssignmentId]
    FROM [tenant].[TrainingAssignment] a
    JOIN [tenant].[OwnTraining] o ON o.[TenantId] = a.[TenantId] AND o.[OwnTrainingId] = a.[OwnTrainingId] AND o.[RemovedUtc] IS NULL
    JOIN [tenant].[Employee] e ON e.[TenantId] = a.[TenantId] AND e.[EmployeeId] = a.[EmployeeId] AND e.[IsArchived] = 0
    CROSS APPLY (SELECT TOP (1) x.[OwnTrainingVersionId] FROM [tenant].[OwnTrainingVersion] x
                 WHERE x.[TenantId] = a.[TenantId] AND x.[OwnTrainingId] = a.[OwnTrainingId]
                 ORDER BY x.[OwnTrainingVersionId] DESC) v
    WHERE a.[TenantId] = @TenantId AND a.[WithdrawnUtc] IS NULL
      AND NOT EXISTS (SELECT 1 FROM [tenant].[TrainingCompletion] c
                      JOIN [tenant].[OwnTrainingVersion] cv ON cv.[OwnTrainingVersionId] = c.[OwnTrainingVersionId]
                      WHERE c.[TenantId] = @TenantId AND c.[EmployeeId] = a.[EmployeeId]
                        AND cv.[OwnTrainingId] = a.[OwnTrainingId] AND c.[CompletedUtc] >= a.[AssignedUtc]);
