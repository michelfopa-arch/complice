-- Active employees who have a start date, with the latest date of each new-hire step (NULL: not done).
-- PackSentUtc: when the latest pack was emailed (NH-02: sending again within 24 hours asks first).
-- EsaPosterLinkOn: the day a pack email linked to the Ontario poster (NH-04: not "given" until the owner says so);
-- EsaPosterOpenedOn: the first time the person opened it through our link; EsaPosterMethod: how the owner gave it.
-- AddedUtc: when the employee was added to Complice (NewHireData.IsNewHire compares it with the first day).
-- AddedAsNewHire: the owner's answer when adding the person by hand (0: already working here, never a new hire).
-- RightsOpenedOn (Québec, roadmap #103): the first time the person opened the CNESST rights page through our link.
-- PackDoneUtc (roadmap #103): when every step of the new-hire pack was done (the owners were emailed then).
-- @EmployeeId: only that employee.
CREATE PROCEDURE [tenant].[NewHire_List]
    @TenantId   INT,
    @EmployeeId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT e.[EmployeeId], e.[FullName], e.[Email], e.[StartedOn], e.[CreatedUtc] AS [AddedUtc], e.[AddedAsNewHire],
           (SELECT MAX(s.[DoneOn]) FROM [tenant].[NewHireStep] s WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = e.[EmployeeId] AND s.[StepCode] = 'pack_sent') AS [PackSentOn],
           (SELECT MAX(s.[RecordedUtc]) FROM [tenant].[NewHireStep] s WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = e.[EmployeeId] AND s.[StepCode] = 'pack_sent') AS [PackSentUtc],
           (SELECT MAX(s.[DoneOn]) FROM [tenant].[NewHireStep] s WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = e.[EmployeeId] AND s.[StepCode] = 'esa_poster_link') AS [EsaPosterLinkOn],
           (SELECT MIN(s.[DoneOn]) FROM [tenant].[NewHireStep] s WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = e.[EmployeeId] AND s.[StepCode] = 'esa_poster_open') AS [EsaPosterOpenedOn],
           (SELECT TOP (1) s.[Method] FROM [tenant].[NewHireStep] s WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = e.[EmployeeId] AND s.[StepCode] = 'esa_poster' ORDER BY s.[NewHireStepId] DESC) AS [EsaPosterMethod],
           (SELECT MAX(s.[DoneOn]) FROM [tenant].[NewHireStep] s WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = e.[EmployeeId] AND s.[StepCode] = 'esa_poster') AS [EsaPosterOn],
           (SELECT MAX(s.[DoneOn]) FROM [tenant].[NewHireStep] s WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = e.[EmployeeId] AND s.[StepCode] = 'job_info') AS [JobInfoOn],
           (SELECT MAX(s.[DoneOn]) FROM [tenant].[NewHireStep] s WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = e.[EmployeeId] AND s.[StepCode] = 'safety_info') AS [SafetyInfoOn],
           (SELECT MIN(s.[DoneOn]) FROM [tenant].[NewHireStep] s WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = e.[EmployeeId] AND s.[StepCode] = 'rights_open') AS [RightsOpenedOn],
           (SELECT MIN(s.[RecordedUtc]) FROM [tenant].[NewHireStep] s WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = e.[EmployeeId] AND s.[StepCode] = 'pack_done') AS [PackDoneUtc]
    FROM [tenant].[Employee] e
    WHERE e.[TenantId] = @TenantId AND e.[IsArchived] = 0 AND e.[StartedOn] IS NOT NULL
      AND (@EmployeeId IS NULL OR e.[EmployeeId] = @EmployeeId)
    ORDER BY e.[StartedOn] DESC, e.[FullName];
END;
