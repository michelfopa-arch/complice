-- Turns the automatic reminders to staff on or off for the business (roadmap #87, slice G). Errors: 50024 TENANT_NOT_FOUND.
CREATE PROCEDURE [tenant].[Tenant_SetStaffReminders]
    @TenantId INT,
    @Enabled  BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [tenant].[Tenant] SET [StaffRemindersEnabled] = @Enabled
    WHERE [TenantId] = @TenantId AND [IsArchived] = 0;

    IF @@ROWCOUNT = 0
        THROW 50024, N'TENANT_NOT_FOUND', 1;
END;
