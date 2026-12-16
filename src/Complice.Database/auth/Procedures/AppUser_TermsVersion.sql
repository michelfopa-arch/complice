-- The version of the terms of use the person last accepted (auth.TermsAcceptance), or NULL: the app asks again when it
-- is not the current one. Reads auth.AppUser only, so it works on any connection.
CREATE PROCEDURE [auth].[AppUser_TermsVersion]
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [TermsVersion] FROM [auth].[AppUser] WHERE [UserId] = @UserId AND [DeletedUtc] IS NULL;
END;
