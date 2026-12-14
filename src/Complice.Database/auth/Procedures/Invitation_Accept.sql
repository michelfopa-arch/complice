-- The invitee confirms: the link proves the email, so this also signs them in. Creates the user if needed, then by kind:
--   manager: joins the business as a manager;
--   owner: becomes the owner of a business their accountant set up (roadmap #24); the accountant stays on it;
--   accountant: the business becomes a client of their practice (created if they have none) and opens for them.
-- Returns the user, like LoginCode_Verify. Runs on a connection for @TenantId (Invitation_TenantGet), so the business
-- row is visible.
-- Errors: 50084 INVITATION_INVALID (unknown, used, revoked or expired, or the business got an owner meanwhile),
--         50081 USER_HAS_BUSINESS, 50094 CLIENT_LIMIT, 50095 HAS_ACCOUNTANT.
CREATE PROCEDURE [auth].[Invitation_Accept]
    @TenantId   INT,
    @TokenHash  BINARY(32),
    @MaxClients INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @InvitationId INT, @Email NVARCHAR(256), @Culture CHAR(2), @Kind VARCHAR(10), @LegalName NVARCHAR(200);

    BEGIN TRANSACTION;
    SELECT @InvitationId = i.[InvitationId], @Email = i.[Email], @Culture = i.[Culture], @Kind = i.[Kind], @LegalName = t.[LegalName]
    FROM [auth].[Invitation] i WITH (UPDLOCK, ROWLOCK)
    JOIN [tenant].[Tenant] t ON t.[TenantId] = i.[TenantId]
    WHERE i.[TokenHash] = @TokenHash AND i.[TenantId] = @TenantId
      AND i.[AcceptedUtc] IS NULL AND i.[RevokedUtc] IS NULL AND i.[ExpiresUtc] > @Now
      AND t.[IsArchived] = 0;
    IF @InvitationId IS NULL
       OR (@Kind = 'owner' AND EXISTS (SELECT 1 FROM [auth].[AppUser] WITH (UPDLOCK, HOLDLOCK)
                                       WHERE [TenantId] = @TenantId AND [Role] = 'owner' AND [DeletedUtc] IS NULL))
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50084, N'INVITATION_INVALID', 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WITH (UPDLOCK, HOLDLOCK) WHERE [Email] = @Email)
        INSERT INTO [auth].[AppUser] ([Email], [PreferredCulture]) VALUES (@Email, @Culture);
    DECLARE @UserId INT = (SELECT [UserId] FROM [auth].[AppUser] WHERE [Email] = @Email);

    IF @Kind = 'accountant'
    BEGIN
        DECLARE @PracticeId INT = (SELECT [PracticeId] FROM [auth].[Practice] WITH (UPDLOCK, HOLDLOCK) WHERE [OwnerUserId] = @UserId);
        IF @PracticeId IS NULL
        BEGIN
            INSERT INTO [auth].[Practice] ([OwnerUserId], [Name]) VALUES (@UserId, @Email);
            SET @PracticeId = SCOPE_IDENTITY();
        END;
        EXEC [auth].[PracticeClient_Add] @PracticeId = @PracticeId, @TenantId = @TenantId, @ClientName = @LegalName,
            @AddedHow = 'invited', @MaxClients = @MaxClients;
        UPDATE [auth].[AppUser] SET [CurrentClientTenantId] = @TenantId, [LastSignInUtc] = @Now WHERE [UserId] = @UserId;
    END
    ELSE
    BEGIN
        IF EXISTS (SELECT 1 FROM [auth].[AppUser] WHERE [UserId] = @UserId AND [TenantId] IS NOT NULL)
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50081, N'USER_HAS_BUSINESS', 1;
        END;
        -- Joining a business of one's own: no client stays open over it.
        UPDATE [auth].[AppUser]
        SET [TenantId] = @TenantId, [Role] = @Kind, [LastSignInUtc] = @Now, [CurrentClientTenantId] = NULL
        WHERE [UserId] = @UserId;
    END;

    UPDATE [auth].[Invitation]
    SET [AcceptedUtc] = @Now, [AcceptedUserId] = @UserId
    WHERE [InvitationId] = @InvitationId;
    COMMIT TRANSACTION;

    SELECT f.[UserId], f.[PublicId], f.[Email], f.[DisplayName], f.[TenantId], f.[PreferredCulture], f.[Role], f.[ClientName], f.[HasPractice], f.[SessionVersion]
    FROM [auth].[fn_SignedInUser](@UserId) f;
END;
