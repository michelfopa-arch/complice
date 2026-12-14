-- Reads a user, to refresh the sign-in cookie when the user's business changed elsewhere.
CREATE PROCEDURE [auth].[AppUser_Get]
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT f.[UserId], f.[PublicId], f.[Email], f.[DisplayName], f.[TenantId], f.[PreferredCulture], f.[Role], f.[ClientName], f.[HasPractice], f.[SessionVersion]
    FROM [auth].[fn_SignedInUser](@UserId) f;
END;
