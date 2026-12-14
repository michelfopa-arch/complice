-- Ends every sign-in session of a user: signing out, "sign out everywhere" on the account page. Each cookie carries
-- the session version it was made with, and the app's recheck (about once a minute) signs out a cookie whose version
-- is older. Returns the new version (0 rows when the user is gone), so the caller can keep the current browser signed in.
CREATE PROCEDURE [auth].[AppUser_EndSessions]
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [auth].[AppUser]
    SET [SessionVersion] += 1
    OUTPUT inserted.[SessionVersion]
    WHERE [UserId] = @UserId AND [DeletedUtc] IS NULL;
END;
