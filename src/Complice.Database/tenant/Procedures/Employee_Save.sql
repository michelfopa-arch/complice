-- Adds an employee (@EmployeeId null) or changes one. Returns the EmployeeId.
-- Errors: 50023 NAME_REQUIRED, 50050 EMAIL_TAKEN, 50051 EMPLOYEE_NOT_FOUND.
CREATE PROCEDURE [tenant].[Employee_Save]
    @TenantId         INT,
    @EmployeeId       INT           = NULL,
    @FullName         NVARCHAR(200),
    @Email            NVARCHAR(256) = NULL,
    @JobTitle         NVARCHAR(100) = NULL,
    @PreferredCulture CHAR(2)       = 'en'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @FullName = LTRIM(RTRIM(@FullName));
    SET @Email = NULLIF(LOWER(LTRIM(RTRIM(@Email))), N'');
    SET @JobTitle = NULLIF(LTRIM(RTRIM(@JobTitle)), N'');
    IF @FullName IS NULL OR @FullName = N''
        THROW 50023, N'NAME_REQUIRED', 1;

    IF @Email IS NOT NULL AND EXISTS
        (SELECT 1 FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [Email] = @Email AND [EmployeeId] <> COALESCE(@EmployeeId, 0))
        THROW 50050, N'EMAIL_TAKEN', 1;

    IF @EmployeeId IS NULL
    BEGIN
        INSERT INTO [tenant].[Employee] ([TenantId], [FullName], [Email], [JobTitle], [PreferredCulture])
        VALUES (@TenantId, @FullName, @Email, @JobTitle, @PreferredCulture);
        SET @EmployeeId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE [tenant].[Employee]
        SET [FullName] = @FullName, [Email] = @Email, [JobTitle] = @JobTitle, [PreferredCulture] = @PreferredCulture
        WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId;
        IF @@ROWCOUNT = 0
            THROW 50051, N'EMPLOYEE_NOT_FOUND', 1;
    END;

    SELECT @EmployeeId AS [EmployeeId];
END;
