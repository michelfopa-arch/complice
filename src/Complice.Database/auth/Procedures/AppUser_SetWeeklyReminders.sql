-- A signed-in user turns their own weekly reminder on or off (My account, roadmap #14).
CREATE PROCEDURE [auth].[AppUser_SetWeeklyReminders]
    @UserId INT,
    @On     BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [auth].[AppUser] SET [WeeklyReminders] = @On WHERE [UserId] = @UserId AND [DeletedUtc] IS NULL;
END;
