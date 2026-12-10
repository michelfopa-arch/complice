-- The people who sign in for a business, with their language: who gets its reminder emails.
CREATE PROCEDURE [auth].[TenantUser_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT u.[Email], u.[DisplayName], u.[PreferredCulture]
    FROM [auth].[AppUser] u
    WHERE u.[TenantId] = @TenantId
    ORDER BY u.[UserId];
END;
