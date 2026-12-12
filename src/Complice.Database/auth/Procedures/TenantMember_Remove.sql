-- The owner removes a manager: the user keeps their account but no longer opens this business. The owner can also
-- remove the business's accountant (roadmap #24): their practice stops working on it.
-- Returns 1 when removed, else 0 (neither a manager nor the accountant of this business). Errors: 50080 OWNER_REQUIRED.
CREATE PROCEDURE [auth].[TenantMember_Remove]
    @TenantId    INT,
    @ActorUserId INT,
    @UserId      INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF NOT EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId AND [Role] = 'owner')
        THROW 50080, N'OWNER_REQUIRED', 1;

    BEGIN TRANSACTION;
    UPDATE [auth].[AppUser]
    SET [TenantId] = NULL, [Role] = 'owner'
    WHERE [UserId] = @UserId AND [TenantId] = @TenantId AND [Role] = 'manager';
    DECLARE @Removed INT = @@ROWCOUNT;

    -- The accountant, only by a real owner: an accountant working on a business with no owner yet removes it from their
    -- own list instead (PracticeClient_Remove).
    IF @Removed = 0 AND EXISTS (SELECT 1 FROM [auth].[AppUser] WHERE [UserId] = @ActorUserId AND [TenantId] = @TenantId AND [Role] = 'owner')
    BEGIN
        UPDATE pc SET [RemovedUtc] = SYSUTCDATETIME()
        FROM [auth].[PracticeClient] pc
        JOIN [auth].[Practice] p ON p.[PracticeId] = pc.[PracticeId]
        WHERE pc.[TenantId] = @TenantId AND pc.[RemovedUtc] IS NULL AND p.[OwnerUserId] = @UserId;
        SET @Removed = @@ROWCOUNT;
        IF @Removed > 0
            UPDATE [auth].[AppUser] SET [CurrentClientTenantId] = NULL WHERE [UserId] = @UserId AND [CurrentClientTenantId] = @TenantId;
    END;
    COMMIT TRANSACTION;

    SELECT CAST(@Removed AS BIT) AS [Removed];
END;
