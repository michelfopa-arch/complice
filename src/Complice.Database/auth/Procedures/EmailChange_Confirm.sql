-- Confirms an email change: the user signs in with the new address from now on, the old address gets the notice
-- (@Subject/@HtmlBody/@TextBody, built by the app), its unused sign-in codes stop working and the user's other
-- sessions end (AppUser.SessionVersion).
-- Returns Status: 'changed' (with UserId), 'invalid' (unknown, used, cancelled or expired link) or 'in_use'
-- (another account has the new address; nothing changes).
CREATE PROCEDURE [auth].[EmailChange_Confirm]
    @TokenHash BINARY(32),
    @Subject   NVARCHAR(400),
    @HtmlBody  NVARCHAR(MAX),
    @TextBody  NVARCHAR(MAX),
    @JurisdictionCode CHAR(2) = NULL   -- the site the person is on (AD-34)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @EmailChangeId INT, @UserId INT, @NewEmail NVARCHAR(256), @OldEmail NVARCHAR(256);

    BEGIN TRANSACTION;

    SELECT @EmailChangeId = c.[EmailChangeId], @UserId = c.[UserId], @NewEmail = c.[NewEmail], @OldEmail = u.[Email]
    FROM [auth].[EmailChange] c WITH (UPDLOCK, ROWLOCK)
    JOIN [auth].[AppUser] u WITH (UPDLOCK) ON u.[UserId] = c.[UserId]
    WHERE c.[TokenHash] = @TokenHash
      AND c.[ConfirmedUtc] IS NULL AND c.[CancelledUtc] IS NULL
      AND c.[ExpiresUtc] > @Now
      AND u.[DeletedUtc] IS NULL;

    IF @EmailChangeId IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        SELECT 'invalid' AS [Status], CAST(NULL AS INT) AS [UserId];
        RETURN;
    END;

    IF EXISTS (SELECT 1 FROM [auth].[AppUser] WITH (UPDLOCK, HOLDLOCK) WHERE [Email] = @NewEmail AND [UserId] <> @UserId)
    BEGIN
        ROLLBACK TRANSACTION;
        SELECT 'in_use' AS [Status], CAST(NULL AS INT) AS [UserId];
        RETURN;
    END;

    -- Every session made with the old address ends (the confirming browser is signed in again by the app).
    UPDATE [auth].[AppUser] SET [Email] = @NewEmail, [SessionVersion] += 1 WHERE [UserId] = @UserId;
    UPDATE [auth].[EmailChange] SET [ConfirmedUtc] = @Now WHERE [EmailChangeId] = @EmailChangeId;
    UPDATE [auth].[EmailChange] SET [CancelledUtc] = @Now
    WHERE [UserId] = @UserId AND [ConfirmedUtc] IS NULL AND [CancelledUtc] IS NULL;
    UPDATE [auth].[LoginCode] SET [ExpiresUtc] = @Now WHERE [Email] = @OldEmail AND [ConsumedUtc] IS NULL AND [ExpiresUtc] > @Now;

    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [JurisdictionCode])
    VALUES (@OldEmail, @Subject, @HtmlBody, @TextBody, @JurisdictionCode);

    COMMIT TRANSACTION;
    SELECT 'changed' AS [Status], @UserId AS [UserId];
END;
