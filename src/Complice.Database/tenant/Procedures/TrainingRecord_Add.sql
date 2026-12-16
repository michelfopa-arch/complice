-- Records that one employee completed a training. Returns the new TrainingRecordId.
-- The same checks, defaults and journal entry as tenant.TrainingRecord_AddMany, which does the work.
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

    DECLARE @EmployeeIdsJson NVARCHAR(40) = CONCAT(N'[', ISNULL(@EmployeeId, 0), N']');
    EXEC [tenant].[TrainingRecord_AddMany] @TenantId = @TenantId, @ActorUserId = @ActorUserId, @EmployeeIdsJson = @EmployeeIdsJson,
        @TrainingCode = @TrainingCode, @CompletedOn = @CompletedOn, @ExpiresOn = @ExpiresOn, @Provider = @Provider,
        @FileKey = @FileKey, @FileName = @FileName, @ContentType = @ContentType;
END;
