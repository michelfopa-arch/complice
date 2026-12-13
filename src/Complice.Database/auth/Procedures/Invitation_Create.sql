-- The owner invites someone: records the invitation and queues its email (sensitive: it holds the link).
-- @Kind manager: joins the team; a business has at most @MaxManagers managers, counting pending invitations; paid plan.
-- @Kind owner: an accountant hands a business they set up to its owner (roadmap #24); only while it has no owner.
-- @Kind accountant: the business invites its accountant's practice (roadmap #24); only while it has none.
-- A pending invitation for the same email is replaced, and so is a pending owner or accountant invitation.
-- Returns the new InvitationId.
-- Errors: 50080 OWNER_REQUIRED, 50060 PLAN_REQUIRED, 50081 USER_HAS_BUSINESS (the email signs in for another business),
--         50082 ALREADY_MEMBER, 50083 USER_LIMIT, 50084 INVITATION_INVALID (bad email), 50095 HAS_ACCOUNTANT,
--         50098 BUSINESS_HAS_OWNER.
CREATE PROCEDURE [auth].[Invitation_Create]
    @TenantId    INT,
    @ActorUserId INT,
    @Email       NVARCHAR(256),
    @Culture     CHAR(2),
    @TokenHash   BINARY(32),
    @Subject     NVARCHAR(300),
    @HtmlBody    NVARCHAR(MAX),
    @TextBody    NVARCHAR(MAX),
    @ValidDays   INT = 7,
    @MaxManagers INT = 2,
    @Kind        VARCHAR(10) = 'manager'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Email = LOWER(LTRIM(RTRIM(@Email)));
    IF @Email IS NULL OR @Email NOT LIKE N'%_@_%._%' OR @Culture NOT IN ('en', 'fr') OR @Kind NOT IN ('manager', 'owner', 'accountant')
        THROW 50084, N'INVITATION_INVALID', 1;
    IF NOT EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId AND [Role] = 'owner')
        THROW 50080, N'OWNER_REQUIRED', 1;
    IF @Kind = 'manager' AND EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    BEGIN TRANSACTION;
    -- One invitation at a time per business, so two at once cannot both take the last seat. A lock on the business,
    -- not range locks on AppUser: those cover the whole table and deadlocked with sign-ups.
    DECLARE @Resource NVARCHAR(255) = CONCAT(N'invitation:', @TenantId);
    EXEC sp_getapplock @Resource = @Resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction';

    DECLARE @ExistingTenant INT = (SELECT [TenantId] FROM [auth].[AppUser] WITH (UPDLOCK, HOLDLOCK) WHERE [Email] = @Email);
    IF @ExistingTenant = @TenantId
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50082, N'ALREADY_MEMBER', 1;
    END;
    -- An accountant keeps their own business; a manager or an owner signs in for one business only.
    IF @ExistingTenant IS NOT NULL AND @Kind <> 'accountant'
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50081, N'USER_HAS_BUSINESS', 1;
    END;
    IF @Kind = 'owner' AND EXISTS (SELECT 1 FROM [auth].[AppUser] WHERE [TenantId] = @TenantId AND [Role] = 'owner' AND [DeletedUtc] IS NULL)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50098, N'BUSINESS_HAS_OWNER', 1;
    END;
    IF @Kind = 'accountant' AND EXISTS (SELECT 1 FROM [auth].[PracticeClient] WHERE [TenantId] = @TenantId AND [RemovedUtc] IS NULL)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50095, N'HAS_ACCOUNTANT', 1;
    END;

    -- A new invitation to the same person replaces the pending one; there is one pending owner or accountant at most.
    UPDATE [auth].[Invitation]
    SET [RevokedUtc] = @Now
    WHERE [TenantId] = @TenantId AND ([Email] = @Email OR ([Kind] = @Kind AND @Kind <> 'manager'))
      AND [AcceptedUtc] IS NULL AND [RevokedUtc] IS NULL AND [ExpiresUtc] > @Now;

    IF @Kind = 'manager'
       AND (SELECT COUNT(*) FROM [auth].[AppUser] WHERE [TenantId] = @TenantId AND [Role] = 'manager')
         + (SELECT COUNT(*) FROM [auth].[Invitation]
            WHERE [TenantId] = @TenantId AND [Kind] = 'manager'
              AND [AcceptedUtc] IS NULL AND [RevokedUtc] IS NULL AND [ExpiresUtc] > @Now) >= @MaxManagers
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50083, N'USER_LIMIT', 1;
    END;

    INSERT INTO [auth].[Invitation] ([TenantId], [Email], [Culture], [TokenHash], [ExpiresUtc], [InvitedByUserId], [Kind])
    VALUES (@TenantId, @Email, @Culture, @TokenHash, DATEADD(DAY, @ValidDays, @Now), @ActorUserId, @Kind);
    DECLARE @InvitationId INT = SCOPE_IDENTITY();

    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode])
    VALUES (@Email, @Subject, @HtmlBody, @TextBody, 1, (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId));
    COMMIT TRANSACTION;

    SELECT @InvitationId AS [InvitationId];
END;
