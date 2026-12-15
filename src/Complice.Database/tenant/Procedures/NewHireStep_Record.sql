-- The owner records a new-hire step done by hand: the employment standards poster given ('esa_poster', with
-- @Method: 'printed', 'email' or 'link', NH-04) or the written job information given ('job_info'), or in Québec the
-- health and safety information given ('safety_info'). @Method is kept only for the poster.
-- Errors: 50031 DATE_INVALID (in the future or before 1950), 50073 NEW_HIRE_INVALID (unknown step or method, or an
-- unknown or archived employee).
CREATE PROCEDURE [tenant].[NewHireStep_Record]
    @TenantId    INT,
    @ActorUserId INT,
    @EmployeeId  INT,
    @StepCode    VARCHAR(20),
    @DoneOn      DATE,
    @Method      VARCHAR(10) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @DoneOn IS NULL OR @DoneOn > [rules].[fn_Today]() OR @DoneOn < '1950-01-01'
        THROW 50031, N'DATE_INVALID', 1;
    IF @StepCode NOT IN ('esa_poster', 'job_info', 'safety_info')
       OR (@Method IS NOT NULL AND @Method NOT IN ('printed', 'email', 'link'))
       OR NOT EXISTS (SELECT 1 FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [IsArchived] = 0)
        THROW 50073, N'NEW_HIRE_INVALID', 1;

    INSERT INTO [tenant].[NewHireStep] ([TenantId], [EmployeeId], [StepCode], [DoneOn], [RecordedByUserId], [Method])
    VALUES (@TenantId, @EmployeeId, @StepCode, @DoneOn, @ActorUserId, CASE WHEN @StepCode = 'esa_poster' THEN @Method END);
END;
