-- The owner closes the business (roadmap #13). Run on a connection for that tenant. Typing the business name confirms.
-- At once: the business is archived, managers lose access (their own accounts stay), the owner's account is erased,
-- invitations, signing links and the calendar feed stop working. The data and files are deleted after
-- @KeepDays by RetentionWorker (ops.TenantClosure). The app cancels the Stripe subscription before calling this.
-- The closing email (when @NoticeSubject is given) goes to the owner's address, read before it is erased, from the
-- business's province. It carries the download link whose hash is @DownloadTokenHash (the copy of the records the app
-- saved just before): its body is sensitive, cleared once sent.
-- Errors: 50080 OWNER_REQUIRED, 50091 NAME_MISMATCH, 50097 REMOVE_CLIENTS_FIRST (the owner is also an accountant with clients).
CREATE PROCEDURE [tenant].[Tenant_Close]
    @TenantId    INT,
    @ActorUserId INT,
    @ConfirmName NVARCHAR(200),
    @KeepDays    INT = 30,
    @DownloadTokenHash BINARY(32) = NULL,
    @NoticeSubject NVARCHAR(400) = NULL,
    @NoticeHtml    NVARCHAR(MAX) = NULL,
    @NoticeText    NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @PublicId UNIQUEIDENTIFIER, @LegalName NVARCHAR(200), @JurisdictionCode CHAR(2), @OwnerEmail NVARCHAR(256);

    BEGIN TRANSACTION;

    IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WITH (UPDLOCK)
                   WHERE [UserId] = @ActorUserId AND [TenantId] = @TenantId AND [Role] = 'owner' AND [DeletedUtc] IS NULL)
        THROW 50080, N'OWNER_REQUIRED', 1;

    SELECT @PublicId = [PublicId], @LegalName = [LegalName], @JurisdictionCode = [JurisdictionCode]
    FROM [tenant].[Tenant] WITH (UPDLOCK)
    WHERE [TenantId] = @TenantId;

    IF @LegalName IS NULL OR LTRIM(RTRIM(@LegalName)) <> LTRIM(RTRIM(ISNULL(@ConfirmName, N'')))
        THROW 50091, N'NAME_MISMATCH', 1;

    SET @OwnerEmail = (SELECT [Email] FROM [auth].[AppUser] WHERE [UserId] = @ActorUserId);

    EXEC [tenant].[Tenant_Archive] @TenantId = @TenantId, @Now = @Now, @KeepDays = @KeepDays;

    UPDATE [ops].[TenantClosure] SET [DownloadTokenHash] = @DownloadTokenHash WHERE [TenantId] = @TenantId;
    EXEC [auth].[AppUser_Erase] @UserId = @ActorUserId, @Now = @Now;

    -- After the erase, which drops the emails still waiting for the old address: this one is the last.
    IF @NoticeSubject IS NOT NULL
        INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode])
        VALUES (@OwnerEmail, @NoticeSubject, @NoticeHtml, @NoticeText, 1, @JurisdictionCode);

    COMMIT TRANSACTION;
END;
