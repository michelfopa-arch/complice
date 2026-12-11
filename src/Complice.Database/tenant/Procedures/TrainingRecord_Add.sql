-- Records that an employee completed a training. Returns the new TrainingRecordId.
-- @ExpiresOn NULL: the course's validity (ValidMonths) is applied, if it has one.
-- Errors: 50031 COMPLETED_DATE_INVALID, 50070 TRAINING_INVALID (unknown course or employee, or an archived
-- employee), 50071 EXPIRY_INVALID, 50060 PLAN_REQUIRED (training records are a paid feature).
CREATE PROCEDURE [tenant].[TrainingRecord_Add]
    @TenantId     INT,
    @ActorUserId  INT,
    @EmployeeId   INT,
    @TrainingCode VARCHAR(40),
    @CompletedOn  DATE,
    @ExpiresOn    DATE          = NULL,
    @Provider     NVARCHAR(200) = NULL,
    @FileKey      NVARCHAR(400) = NULL,
    @FileName     NVARCHAR(200) = NULL,
    @ContentType  VARCHAR(100)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @CompletedOn IS NULL OR @CompletedOn > [rules].[fn_Today]() OR @CompletedOn < '1980-01-01'
        THROW 50031, N'COMPLETED_DATE_INVALID', 1;

    DECLARE @ValidMonths INT, @Found BIT = 0;
    SELECT @ValidMonths = c.[ValidMonths], @Found = 1
    FROM [tenant].[Tenant] t
    JOIN [rules].[TrainingCourse] c ON c.[JurisdictionCode] = t.[JurisdictionCode] AND c.[TrainingCode] = @TrainingCode
    WHERE t.[TenantId] = @TenantId AND t.[IsArchived] = 0;

    IF @Found = 0 OR NOT EXISTS (SELECT 1 FROM [tenant].[Employee]
                                 WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [IsArchived] = 0)
        THROW 50070, N'TRAINING_INVALID', 1;

    IF @ExpiresOn IS NULL AND @ValidMonths IS NOT NULL
        SET @ExpiresOn = DATEADD(MONTH, @ValidMonths, @CompletedOn);
    IF @ExpiresOn IS NOT NULL AND @ExpiresOn <= @CompletedOn
        THROW 50071, N'EXPIRY_INVALID', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    INSERT INTO [tenant].[TrainingRecord]
        ([TenantId], [EmployeeId], [TrainingCode], [CompletedOn], [ExpiresOn], [Provider], [FileKey], [FileName], [ContentType], [RecordedByUserId])
    VALUES
        (@TenantId, @EmployeeId, @TrainingCode, @CompletedOn, @ExpiresOn, NULLIF(LTRIM(RTRIM(@Provider)), N''),
         @FileKey, CASE WHEN @FileKey IS NULL THEN NULL ELSE @FileName END, CASE WHEN @FileKey IS NULL THEN NULL ELSE @ContentType END,
         @ActorUserId);

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS [TrainingRecordId];
END;
