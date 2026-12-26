-- A business's training records that were not removed, newest first, with the employee's name.
-- @EmployeeId: only that employee's records. Archived employees' records are included (they are history).
CREATE PROCEDURE [tenant].[TrainingRecord_List]
    @TenantId   INT,
    @EmployeeId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.[TrainingRecordId], r.[EmployeeId], e.[FullName], e.[IsArchived], r.[TrainingCode],
           r.[CompletedOn], r.[ExpiresOn], r.[Provider], r.[FileName], r.[RecordedUtc], r.[TrainingCompletionId]
    FROM [tenant].[TrainingRecord] r
    JOIN [tenant].[Employee] e ON e.[TenantId] = r.[TenantId] AND e.[EmployeeId] = r.[EmployeeId]
    WHERE r.[TenantId] = @TenantId AND r.[RemovedUtc] IS NULL
      AND (@EmployeeId IS NULL OR r.[EmployeeId] = @EmployeeId)
    ORDER BY r.[CompletedOn] DESC, r.[TrainingRecordId] DESC;
END;
