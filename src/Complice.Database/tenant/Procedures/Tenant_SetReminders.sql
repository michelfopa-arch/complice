-- Turns the weekly reminder email on or off for the business. Errors: 50024 TENANT_NOT_FOUND.
CREATE PROCEDURE [tenant].[Tenant_SetReminders]
    @TenantId INT,
    @Enabled  BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [tenant].[Tenant] SET [RemindersEnabled] = @Enabled
    WHERE [TenantId] = @TenantId AND [IsArchived] = 0;

    IF @@ROWCOUNT = 0
        THROW 50024, N'TENANT_NOT_FOUND', 1;
END;
