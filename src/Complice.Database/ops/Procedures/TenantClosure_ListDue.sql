-- Closed businesses whose waiting period is over and whose data is not deleted yet. Read without a tenant.
CREATE PROCEDURE [ops].[TenantClosure_ListDue]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [TenantId], [TenantPublicId]
    FROM [ops].[TenantClosure]
    WHERE [PurgedUtc] IS NULL AND [PurgeAfterUtc] <= SYSUTCDATETIME()
    ORDER BY [TenantId];
END;
