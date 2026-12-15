-- Archives an employee who left (kept for the signature records), or brings one back.
-- Archiving also stops their unused signing links. Writes 'employee.archived' or 'employee.restored' in the journal
-- (roadmap #93); @ActorUserId is who did it (NULL: Complice itself). Errors: 50051 EMPLOYEE_NOT_FOUND.
CREATE PROCEDURE [tenant].[Employee_SetArchived]
    @TenantId    INT,
    @EmployeeId  INT,
    @IsArchived  BIT,
    @ActorUserId INT = NULL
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

    DECLARE @Action VARCHAR(40) = CASE WHEN @IsArchived = 1 THEN 'employee.archived' ELSE 'employee.restored' END;
    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = @Action, @ActorUserId = @ActorUserId,
        @SubjectKind = 'employee', @SubjectId = @EmployeeId, @EmployeeId = @EmployeeId;

    COMMIT TRANSACTION;
END;
