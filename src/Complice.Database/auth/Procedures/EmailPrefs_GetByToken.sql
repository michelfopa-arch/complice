-- The person a "stop these emails" link belongs to, for the email preferences page. No row for an unknown token.
CREATE PROCEDURE [auth].[EmailPrefs_GetByToken]
    @Token VARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [Email], [WeeklyReminders]
    FROM [auth].[AppUser]
    WHERE [EmailPrefsToken] = @Token AND [DeletedUtc] IS NULL;
END;
