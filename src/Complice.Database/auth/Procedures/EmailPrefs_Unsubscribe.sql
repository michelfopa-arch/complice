-- The "stop these emails" link or the mail app's one-click unsubscribe (RFC 8058): turns the weekly reminder off and
-- drops reminder emails still waiting for this person. It can only turn emails off. Returns 1 when the token is known.
CREATE PROCEDURE [auth].[EmailPrefs_Unsubscribe]
    @Token VARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @Email NVARCHAR(256);
    UPDATE [auth].[AppUser] SET [WeeklyReminders] = 0, @Email = [Email]
    WHERE [EmailPrefsToken] = @Token AND [DeletedUtc] IS NULL;

    IF @Email IS NOT NULL
        DELETE FROM [ops].[EmailOutbox]
        WHERE [ToAddress] = @Email AND [Status] = 'P' AND [ListUnsubscribeUrl] LIKE N'%/' + @Token;

    COMMIT TRANSACTION;
    SELECT CAST(CASE WHEN @Email IS NULL THEN 0 ELSE 1 END AS BIT) AS [Found];
END;
