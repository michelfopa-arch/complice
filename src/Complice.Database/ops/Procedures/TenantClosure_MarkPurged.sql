-- Called once the business's rows and files are deleted.
CREATE PROCEDURE [ops].[TenantClosure_MarkPurged]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [ops].[TenantClosure] SET [PurgedUtc] = SYSUTCDATETIME() WHERE [TenantId] = @TenantId AND [PurgedUtc] IS NULL;
END;
