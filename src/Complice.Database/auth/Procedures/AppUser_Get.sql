-- Reads a user, to refresh the sign-in cookie when the user's business changed elsewhere.
CREATE PROCEDURE [auth].[AppUser_Get]
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [UserId], [PublicId], [Email], [DisplayName], [TenantId], [PreferredCulture], [Role]
    FROM [auth].[AppUser]
    WHERE [UserId] = @UserId AND [DeletedUtc] IS NULL;
END;
