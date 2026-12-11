-- The owner cancels a pending invitation. Returns 1 when one was cancelled, else 0.
-- Errors: 50080 OWNER_REQUIRED.
CREATE PROCEDURE [auth].[Invitation_Revoke]
    @TenantId     INT,
    @ActorUserId  INT,
    @InvitationId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WHERE [UserId] = @ActorUserId AND [TenantId] = @TenantId AND [Role] = 'owner')
        THROW 50080, N'OWNER_REQUIRED', 1;

    UPDATE [auth].[Invitation]
    SET [RevokedUtc] = SYSUTCDATETIME()
    WHERE [InvitationId] = @InvitationId AND [TenantId] = @TenantId
      AND [AcceptedUtc] IS NULL AND [RevokedUtc] IS NULL;

    SELECT CAST(@@ROWCOUNT AS BIT) AS [Revoked];
END;
