-- The owner closes the business (roadmap #13). Run on a connection for that tenant. Typing the business name confirms.
-- At once: the business is archived, managers lose access (their own accounts stay), the owner's account is erased,
-- invitations, signing links and the calendar feed stop working. The data and files are deleted after
-- @KeepDays by RetentionWorker (ops.TenantClosure). The app cancels the Stripe subscription before calling this.
-- Errors: 50080 OWNER_REQUIRED, 50091 NAME_MISMATCH.
CREATE PROCEDURE [tenant].[Tenant_Close]
    @TenantId    INT,
    @ActorUserId INT,
    @ConfirmName NVARCHAR(200),
    @KeepDays    INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @PublicId UNIQUEIDENTIFIER, @LegalName NVARCHAR(200);

    BEGIN TRANSACTION;

    IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WITH (UPDLOCK)
                   WHERE [UserId] = @ActorUserId AND [TenantId] = @TenantId AND [Role] = 'owner' AND [DeletedUtc] IS NULL)
        THROW 50080, N'OWNER_REQUIRED', 1;

    SELECT @PublicId = [PublicId], @LegalName = [LegalName]
    FROM [tenant].[Tenant] WITH (UPDLOCK)
    WHERE [TenantId] = @TenantId;

    IF @LegalName IS NULL OR LTRIM(RTRIM(@LegalName)) <> LTRIM(RTRIM(ISNULL(@ConfirmName, N'')))
        THROW 50091, N'NAME_MISMATCH', 1;

    UPDATE [tenant].[Tenant] SET [IsArchived] = 1, [RemindersEnabled] = 0 WHERE [TenantId] = @TenantId;

    UPDATE [auth].[Invitation] SET [RevokedUtc] = @Now
    WHERE [TenantId] = @TenantId AND [AcceptedUtc] IS NULL AND [RevokedUtc] IS NULL;
    UPDATE [auth].[SigningToken] SET [ExpiresUtc] = @Now
    WHERE [TenantId] = @TenantId AND [UsedUtc] IS NULL AND [ExpiresUtc] > @Now;
    DELETE FROM [auth].[CalendarFeed] WHERE [TenantId] = @TenantId;

    UPDATE [auth].[AppUser] SET [TenantId] = NULL, [Role] = 'owner'
    WHERE [TenantId] = @TenantId AND [Role] = 'manager';
    EXEC [auth].[AppUser_Erase] @UserId = @ActorUserId, @Now = @Now;

    INSERT INTO [ops].[TenantClosure] ([TenantId], [TenantPublicId], [ClosedUtc], [PurgeAfterUtc])
    VALUES (@TenantId, @PublicId, @Now, DATEADD(DAY, @KeepDays, @Now));

    COMMIT TRANSACTION;
END;
