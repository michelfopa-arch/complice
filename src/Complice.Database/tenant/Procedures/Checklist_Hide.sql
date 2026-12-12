-- Hides the first-run checklist for the whole business. Run on a connection for that tenant.
CREATE PROCEDURE [tenant].[Checklist_Hide]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [tenant].[Tenant] SET [ChecklistHiddenUtc] = SYSUTCDATETIME()
    WHERE [TenantId] = @TenantId AND [ChecklistHiddenUtc] IS NULL;
END;
