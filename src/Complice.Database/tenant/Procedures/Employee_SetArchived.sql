-- Archives an employee who left (kept for the signature records), or brings one back.
-- Archiving also stops their unused signing links. Errors: 50051 EMPLOYEE_NOT_FOUND.
CREATE PROCEDURE [tenant].[Employee_SetArchived]
    @TenantId   INT,
    @EmployeeId INT,
    @IsArchived BIT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE [tenant].[Employee] SET [IsArchived] = @IsArchived WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId;
    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50051, N'EMPLOYEE_NOT_FOUND', 1;
    END;

    IF @IsArchived = 1
        UPDATE [auth].[SigningToken] SET [ExpiresUtc] = DATEADD(SECOND, -1, SYSUTCDATETIME())  -- whole seconds round: stay in the past
        WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [UsedUtc] IS NULL AND [ExpiresUtc] > SYSUTCDATETIME();

    COMMIT TRANSACTION;
END;
