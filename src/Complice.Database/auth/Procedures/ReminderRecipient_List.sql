-- The people who sign in for a business, with their language and email choice: who gets its weekly reminder.
-- Gives each one a "stop these emails" token the first time (roadmap #14). The app leaves out WeeklyReminders = 0,
-- except for the test button in development.
CREATE PROCEDURE [auth].[ReminderRecipient_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    -- NEWID() is evaluated per row, so each user gets a different token; SHA-256 spreads it to 64 hex characters.
    UPDATE [auth].[AppUser]
    SET [EmailPrefsToken] = LOWER(CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', CAST(NEWID() AS VARBINARY(16)) + CRYPT_GEN_RANDOM(16)), 2))
    WHERE [TenantId] = @TenantId AND [EmailPrefsToken] IS NULL AND [DeletedUtc] IS NULL;

    -- Role: complaint cases (roadmap #25) are shown to the owner only.
    SELECT u.[Email], u.[DisplayName], u.[PreferredCulture], u.[WeeklyReminders], u.[EmailPrefsToken], u.[Role]
    FROM [auth].[AppUser] u
    WHERE u.[TenantId] = @TenantId AND u.[DeletedUtc] IS NULL
    ORDER BY u.[UserId];
END;
