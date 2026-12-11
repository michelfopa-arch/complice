-- The owner removes a manager: the user keeps their account but no longer opens this business.
-- Returns 1 when removed, else 0 (not a manager of this business). Errors: 50080 OWNER_REQUIRED.
CREATE PROCEDURE [auth].[TenantMember_Remove]
    @TenantId    INT,
    @ActorUserId INT,
    @UserId      INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WHERE [UserId] = @ActorUserId AND [TenantId] = @TenantId AND [Role] = 'owner')
        THROW 50080, N'OWNER_REQUIRED', 1;

    UPDATE [auth].[AppUser]
    SET [TenantId] = NULL, [Role] = 'owner'
    WHERE [UserId] = @UserId AND [TenantId] = @TenantId AND [Role] = 'manager';

    SELECT CAST(@@ROWCOUNT AS BIT) AS [Removed];
END;
