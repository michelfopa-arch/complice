-- The invitee confirms: the link proves the email, so this also signs them in. Creates the user if needed
-- and joins them to the business as a manager. Returns the user, like LoginCode_Verify.
-- Runs on a connection for @TenantId (Invitation_TenantGet), so the business row is visible.
-- Errors: 50084 INVITATION_INVALID (unknown, used, revoked or expired), 50081 USER_HAS_BUSINESS.
CREATE PROCEDURE [auth].[Invitation_Accept]
    @TenantId  INT,
    @TokenHash BINARY(32)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @InvitationId INT, @Email NVARCHAR(256), @Culture CHAR(2);

    BEGIN TRANSACTION;

    SELECT @InvitationId = i.[InvitationId], @Email = i.[Email], @Culture = i.[Culture]
    FROM [auth].[Invitation] i WITH (UPDLOCK, ROWLOCK)
    JOIN [tenant].[Tenant] t ON t.[TenantId] = i.[TenantId]
    WHERE i.[TokenHash] = @TokenHash AND i.[TenantId] = @TenantId
      AND i.[AcceptedUtc] IS NULL AND i.[RevokedUtc] IS NULL AND i.[ExpiresUtc] > @Now
      AND t.[IsArchived] = 0;

    IF @InvitationId IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50084, N'INVITATION_INVALID', 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WITH (UPDLOCK, HOLDLOCK) WHERE [Email] = @Email)
        INSERT INTO [auth].[AppUser] ([Email], [PreferredCulture]) VALUES (@Email, @Culture);

    IF EXISTS (SELECT 1 FROM [auth].[AppUser] WHERE [Email] = @Email AND [TenantId] IS NOT NULL)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50081, N'USER_HAS_BUSINESS', 1;
    END;

    UPDATE [auth].[AppUser]
    SET [TenantId] = @TenantId, [Role] = 'manager', [LastSignInUtc] = @Now
    WHERE [Email] = @Email;

    UPDATE [auth].[Invitation]
    SET [AcceptedUtc] = @Now, [AcceptedUserId] = (SELECT [UserId] FROM [auth].[AppUser] WHERE [Email] = @Email)
    WHERE [InvitationId] = @InvitationId;

    COMMIT TRANSACTION;

    SELECT [UserId], [PublicId], [Email], [DisplayName], [TenantId], [PreferredCulture], [Role]
    FROM [auth].[AppUser]
    WHERE [Email] = @Email;
END;
