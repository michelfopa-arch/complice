-- Adds an employee (@EmployeeId null) or changes one. Returns the EmployeeId.
-- Errors: 50023 NAME_REQUIRED, 50050 EMAIL_TAKEN, 50051 EMPLOYEE_NOT_FOUND, 50031 STARTED_DATE_INVALID
-- (@StartedOn more than a year ahead or before 1950).
-- @AddedAsNewHire (roadmap #87): the owner's answer when adding by hand, 1 a new hire, 0 already working here. NULL
-- keeps what was saved (editing, importing).
-- @DoubleClickSeconds (quality loop round 3, LR3-02): when adding by hand, a person of this business with the same name,
-- address, job title, language and first day added in the last that many seconds is the same form sent twice (a double
-- click): their id is returned and nothing is added. Without it a double click added the person twice (no address) or
-- answered the second click with "address already used" (or an error page when both ran at once). NULL: no guard (import).
CREATE PROCEDURE [tenant].[Employee_Save]
    @TenantId         INT,
    @EmployeeId       INT           = NULL,
    @FullName         NVARCHAR(200),
    @Email            NVARCHAR(256) = NULL,
    @JobTitle         NVARCHAR(100) = NULL,
    @PreferredCulture CHAR(2)       = 'en',
    @StartedOn        DATE          = NULL,
    @AddedAsNewHire   BIT           = NULL,
    @DoubleClickSeconds INT         = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @FullName = LTRIM(RTRIM(@FullName));
    SET @Email = NULLIF(LOWER(LTRIM(RTRIM(@Email))), N'');
    SET @JobTitle = NULLIF(LTRIM(RTRIM(@JobTitle)), N'');
    IF @FullName IS NULL OR @FullName = N''
        THROW 50023, N'NAME_REQUIRED', 1;
    IF @StartedOn IS NOT NULL AND (@StartedOn > DATEADD(YEAR, 1, [rules].[fn_Today]()) OR @StartedOn < '1950-01-01')
        THROW 50031, N'STARTED_DATE_INVALID', 1;

    BEGIN TRANSACTION;

    IF @EmployeeId IS NULL AND @DoubleClickSeconds > 0
    BEGIN
        -- LR3-02: two clicks of the same form run one after the other, so the second one sees the first one's row.
        DECLARE @LockName NVARCHAR(255) = CONCAT(N'tenant.Employee_Save:', @TenantId);
        EXEC sp_getapplock @Resource = @LockName, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
        DECLARE @Same INT = (SELECT TOP (1) [EmployeeId] FROM [tenant].[Employee]
                             WHERE [TenantId] = @TenantId AND [FullName] = @FullName AND [IsArchived] = 0
                               AND ([Email] = @Email OR ([Email] IS NULL AND @Email IS NULL))
                               AND ([JobTitle] = @JobTitle OR ([JobTitle] IS NULL AND @JobTitle IS NULL))
                               AND ([StartedOn] = @StartedOn OR ([StartedOn] IS NULL AND @StartedOn IS NULL))
                               AND [PreferredCulture] = @PreferredCulture
                               AND [CreatedUtc] >= DATEADD(SECOND, -@DoubleClickSeconds, SYSUTCDATETIME())
                             ORDER BY [EmployeeId] DESC);
        IF @Same IS NOT NULL
        BEGIN
            COMMIT TRANSACTION;
            SELECT @Same AS [EmployeeId];
            RETURN;
        END;
    END;

    IF @Email IS NOT NULL AND EXISTS
        (SELECT 1 FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [Email] = @Email AND [EmployeeId] <> COALESCE(@EmployeeId, 0))
        THROW 50050, N'EMAIL_TAKEN', 1;

    IF @EmployeeId IS NULL
    BEGIN
        INSERT INTO [tenant].[Employee] ([TenantId], [FullName], [Email], [JobTitle], [PreferredCulture], [StartedOn], [AddedAsNewHire])
        VALUES (@TenantId, @FullName, @Email, @JobTitle, @PreferredCulture, @StartedOn, @AddedAsNewHire);
        SET @EmployeeId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE [tenant].[Employee]
        SET [FullName] = @FullName, [Email] = @Email, [JobTitle] = @JobTitle, [PreferredCulture] = @PreferredCulture, [StartedOn] = @StartedOn,
            [AddedAsNewHire] = COALESCE(@AddedAsNewHire, [AddedAsNewHire])
        WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId;
        IF @@ROWCOUNT = 0
            THROW 50051, N'EMPLOYEE_NOT_FOUND', 1;
    END;

    COMMIT TRANSACTION;

    SELECT @EmployeeId AS [EmployeeId];
END;
