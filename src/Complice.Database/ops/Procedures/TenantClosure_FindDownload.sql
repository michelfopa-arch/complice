-- The closed business whose closing email carries this download link (Director decision 2026-12-14), while its
-- records are kept: not purged and PurgeAfterUtc not passed. No row otherwise. Read without a tenant.
CREATE PROCEDURE [ops].[TenantClosure_FindDownload]
    @TokenHash BINARY(32)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [TenantId], [TenantPublicId], [ClosedUtc], [PurgeAfterUtc]
    FROM [ops].[TenantClosure]
    WHERE [DownloadTokenHash] = @TokenHash AND [PurgedUtc] IS NULL AND [PurgeAfterUtc] > SYSUTCDATETIME();
END;
