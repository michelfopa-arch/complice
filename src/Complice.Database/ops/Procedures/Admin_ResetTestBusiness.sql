-- Creates a province's test business (roadmap #116), or deletes it and creates it again, empty: the app then fills it
-- through the same procedures as a customer. One transaction: either all of it happens or nothing.
-- Only the business marked IsTest for @JurisdictionCode can be deleted. It is found here, never named by the caller:
-- @ExpectedTenantId is only a check that the page showed the same one (NULL: the page showed none), so a second click
-- or an old page changes nothing. The deletion is the one of a closed business: tenant.Tenant_Archive (access, links
-- and invitations end), then tenant.Tenant_Purge, which accepts only a business recorded in ops.TenantClosure. The app
-- deletes the files afterwards and calls ops.TenantClosure_MarkPurged; if it stops before, the nightly purge does it.
-- @OwnerEmail owns the new business: its user is created when there is none. When that address already signs in for
-- another business, nothing is changed (one email = one account = one business).
-- Returns the owner as tenant.Tenant_Create does, with the new TenantId.
-- Errors: 50170 OPERATOR_REQUIRED (only on the operator connection, AD-23), 50172 TEST_BUSINESS_CHANGED,
--         50173 OWNER_HAS_BUSINESS, and those of tenant.Tenant_Create.
CREATE PROCEDURE [ops].[Admin_ResetTestBusiness]
    @JurisdictionCode CHAR(2),
    @OwnerEmail       NVARCHAR(256),
    @LegalName        NVARCHAR(200),
    @Culture          CHAR(2),
    @AnswersJson      NVARCHAR(MAX),
    @ExpectedTenantId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF ISNULL(CAST(SESSION_CONTEXT(N'Operator') AS INT), 0) <> 1
        THROW 50170, N'OPERATOR_REQUIRED', 1;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    BEGIN TRANSACTION;

    DECLARE @LockName NVARCHAR(255) = CONCAT(N'ops.Admin_ResetTestBusiness:', @JurisdictionCode);
    DECLARE @Lock INT;
    EXEC @Lock = sp_getapplock @Resource = @LockName, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
    IF @Lock < 0
        THROW 50172, N'TEST_BUSINESS_CHANGED', 1;

    DECLARE @OldTenantId INT = (SELECT [TenantId] FROM [tenant].[Tenant]
                                WHERE [JurisdictionCode] = @JurisdictionCode AND [IsTest] = 1 AND [IsArchived] = 0);
    IF ISNULL(@OldTenantId, 0) <> ISNULL(@ExpectedTenantId, 0)
        THROW 50172, N'TEST_BUSINESS_CHANGED', 1;

    DECLARE @UserId INT, @UserTenantId INT;
    SELECT @UserId = [UserId], @UserTenantId = [TenantId]
    FROM [auth].[AppUser] WITH (UPDLOCK, HOLDLOCK) WHERE [Email] = @OwnerEmail;
    IF @UserTenantId IS NOT NULL AND @UserTenantId <> ISNULL(@OldTenantId, 0)
        THROW 50173, N'OWNER_HAS_BUSINESS', 1;

    IF @OldTenantId IS NOT NULL
    BEGIN
        -- Archived as of a moment ago with no days to wait, so the purge below is due.
        DECLARE @ClosedUtc DATETIME2(0) = DATEADD(SECOND, -2, @Now);
        EXEC [tenant].[Tenant_Archive] @TenantId = @OldTenantId, @Now = @ClosedUtc, @KeepDays = 0;
        EXEC [tenant].[Tenant_Purge] @TenantId = @OldTenantId;
    END;

    IF @UserId IS NULL
    BEGIN
        INSERT INTO [auth].[AppUser] ([Email], [PreferredCulture]) VALUES (@OwnerEmail, @Culture);
        SET @UserId = SCOPE_IDENTITY();
    END
    ELSE
        -- Back to a new owner's choices. The terms are asked again when their acceptance went with the old business.
        UPDATE u SET [PreferredCulture] = @Culture, [WeeklyReminders] = 1,
            [TermsVersion] = CASE WHEN EXISTS (SELECT 1 FROM [auth].[TermsAcceptance] a
                                               WHERE a.[UserId] = u.[UserId] AND a.[TermsVersion] = u.[TermsVersion]) THEN u.[TermsVersion] END
        FROM [auth].[AppUser] u WHERE u.[UserId] = @UserId;

    -- No newsletter to a test owner; the row stays, as for anyone who unsubscribed.
    UPDATE [news].[Subscriber] SET [Status] = 'U', [UnsubscribedUtc] = @Now, [ConfirmTokenHash] = NULL WHERE [Email] = @OwnerEmail AND [Status] <> 'U';

    EXEC [tenant].[Tenant_Create] @UserId = @UserId, @JurisdictionCode = @JurisdictionCode, @LegalName = @LegalName,
        @PreferredCulture = @Culture, @AnswersJson = @AnswersJson, @IsTest = 1;

    COMMIT TRANSACTION;
END;
