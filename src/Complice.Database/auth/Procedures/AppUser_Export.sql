-- What Complice keeps about one user, for "Download my data" (roadmap #13).
CREATE PROCEDURE [auth].[AppUser_Export]
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [Email], [DisplayName], [Role], [PreferredCulture], [CreatedUtc], [LastSignInUtc], [WeeklyReminders]
    FROM [auth].[AppUser]
    WHERE [UserId] = @UserId AND [DeletedUtc] IS NULL;
END;
