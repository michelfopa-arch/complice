-- Shared by Tenant_Close (the owner closes) and auth.PracticeClient_Remove (an accountant drops a client that has no
-- owner yet): the business is archived and everyone loses access at once; the data is deleted after @KeepDays
-- (ops.TenantClosure). Call inside the caller's transaction, on a connection for @TenantId.
CREATE PROCEDURE [tenant].[Tenant_Archive]
    @TenantId INT,
    @Now      DATETIME2(0),
    @KeepDays INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @PublicId UNIQUEIDENTIFIER = (SELECT [PublicId] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId);

    UPDATE [tenant].[Tenant] SET [IsArchived] = 1, [RemindersEnabled] = 0 WHERE [TenantId] = @TenantId;

    UPDATE [auth].[Invitation] SET [RevokedUtc] = @Now
    WHERE [TenantId] = @TenantId AND [AcceptedUtc] IS NULL AND [RevokedUtc] IS NULL;
    UPDATE [auth].[SigningToken] SET [ExpiresUtc] = @Now
    WHERE [TenantId] = @TenantId AND [UsedUtc] IS NULL AND [ExpiresUtc] > @Now;
    DELETE FROM [auth].[CalendarFeed] WHERE [TenantId] = @TenantId;

    UPDATE [auth].[AppUser] SET [TenantId] = NULL, [Role] = 'owner'
    WHERE [TenantId] = @TenantId AND [Role] = 'manager';
    -- The accountant's practice stops working on it (roadmap #24).
    UPDATE [auth].[PracticeClient] SET [RemovedUtc] = @Now WHERE [TenantId] = @TenantId AND [RemovedUtc] IS NULL;
    UPDATE [auth].[AppUser] SET [CurrentClientTenantId] = NULL WHERE [CurrentClientTenantId] = @TenantId;

    INSERT INTO [ops].[TenantClosure] ([TenantId], [TenantPublicId], [ClosedUtc], [PurgeAfterUtc])
    VALUES (@TenantId, @PublicId, @Now, DATEADD(DAY, @KeepDays, @Now));
END;
