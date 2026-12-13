-- A signed-in user asks to move their account to a new email address. Cancels their earlier requests, keeps the new
-- one for @ValidMinutes and queues the confirmation email (sensitive: it holds the link). At most @MaxPerHour a user.
-- Whether the address already has an account is checked only at confirmation, so this cannot be used to probe addresses.
-- Returns Status: 'sent', 'same' (already the user's address) or 'limited'.
CREATE PROCEDURE [auth].[EmailChange_Request]
    @UserId       INT,
    @NewEmail     NVARCHAR(256),
    @TokenHash    BINARY(32),
    @Culture      CHAR(2),
    @Subject      NVARCHAR(400),
    @HtmlBody     NVARCHAR(MAX),
    @TextBody     NVARCHAR(MAX),
    @ValidMinutes INT = 60,
    @MaxPerHour   INT = 3,
    @JurisdictionCode CHAR(2) = NULL   -- the site the person is on (AD-34)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    IF EXISTS (SELECT 1 FROM [auth].[AppUser] WHERE [UserId] = @UserId AND [Email] = @NewEmail)
    BEGIN
        SELECT 'same' AS [Status];
        RETURN;
    END;

    BEGIN TRANSACTION;

    IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WITH (UPDLOCK) WHERE [UserId] = @UserId AND [DeletedUtc] IS NULL)
        THROW 50093, N'USER_NOT_FOUND', 1;

    IF (SELECT COUNT(*) FROM [auth].[EmailChange] WHERE [UserId] = @UserId AND [CreatedUtc] > DATEADD(HOUR, -1, @Now)) >= @MaxPerHour
    BEGIN
        COMMIT TRANSACTION;
        SELECT 'limited' AS [Status];
        RETURN;
    END;

    UPDATE [auth].[EmailChange] SET [CancelledUtc] = @Now
    WHERE [UserId] = @UserId AND [ConfirmedUtc] IS NULL AND [CancelledUtc] IS NULL;

    INSERT INTO [auth].[EmailChange] ([UserId], [NewEmail], [TokenHash], [Culture], [ExpiresUtc])
    VALUES (@UserId, @NewEmail, @TokenHash, @Culture, DATEADD(MINUTE, @ValidMinutes, @Now));

    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode])
    VALUES (@NewEmail, @Subject, @HtmlBody, @TextBody, 1, @JurisdictionCode);

    COMMIT TRANSACTION;
    SELECT 'sent' AS [Status];
END;
