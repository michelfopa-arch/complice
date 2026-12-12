-- What the invitation page shows before the invitee confirms: the business and the email invited.
-- No row when the link is unknown, used, revoked or expired. Runs on a connection for @TenantId (Invitation_TenantGet).
CREATE PROCEDURE [auth].[Invitation_Find]
    @TenantId  INT,
    @TokenHash BINARY(32)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT i.[Email], t.[LegalName], i.[Culture], i.[Kind]
    FROM [auth].[Invitation] i
    JOIN [tenant].[Tenant] t ON t.[TenantId] = i.[TenantId]
    WHERE i.[TokenHash] = @TokenHash AND i.[TenantId] = @TenantId
      AND i.[AcceptedUtc] IS NULL AND i.[RevokedUtc] IS NULL AND i.[ExpiresUtc] > SYSUTCDATETIME()
      AND t.[IsArchived] = 0;
END;
