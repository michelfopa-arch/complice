-- Records that the signed-in person accepted the terms of use of @TermsVersion (Director decision 2026-12-16), once per
-- version: returns 1 when recorded, 0 when this person had already accepted that version. The row takes the person's
-- own business (NULL before they set one up); auth.AppUser.TermsVersion keeps the latest version accepted.
-- Runs on a connection with no tenant (an accountant may have a client's business open): the business is read here.
-- Errors: 50121 NOT_ALLOWED (no such user, or a deleted one).
CREATE PROCEDURE [auth].[TermsAcceptance_Record]
    @UserId           INT,
    @TermsVersion     VARCHAR(20),
    @Culture          CHAR(2),
    @JurisdictionCode CHAR(2)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @TenantId INT, @Found BIT = 0;
    SELECT @TenantId = [TenantId], @Found = 1
    FROM [auth].[AppUser] WITH (UPDLOCK, ROWLOCK)
    WHERE [UserId] = @UserId AND [DeletedUtc] IS NULL;
    IF @Found = 0
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50121, N'NOT_ALLOWED', 1;
    END;

    DECLARE @Recorded INT = 0;
    -- This table is under RLS and the connection has no tenant: AppUser's version says whether it was accepted.
    IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WHERE [UserId] = @UserId AND [TermsVersion] = @TermsVersion)
    BEGIN
        INSERT INTO [auth].[TermsAcceptance] ([TenantId], [UserId], [TermsVersion], [Culture], [JurisdictionCode])
        VALUES (@TenantId, @UserId, @TermsVersion, CASE WHEN @Culture = 'fr' THEN 'fr' ELSE 'en' END,
                CASE WHEN @JurisdictionCode = 'QC' THEN 'QC' ELSE 'ON' END);
        SET @Recorded = 1;
    END;

    UPDATE [auth].[AppUser] SET [TermsVersion] = @TermsVersion WHERE [UserId] = @UserId;

    COMMIT TRANSACTION;

    SELECT @Recorded AS [Recorded];
END;
