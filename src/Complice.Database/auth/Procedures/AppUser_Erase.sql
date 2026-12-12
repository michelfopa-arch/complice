-- Shared by AppUser_Delete and tenant.Tenant_Close: replaces the user's email and name, detaches them from any
-- business and removes what was tied to the old address (pending email changes, sign-in codes, waiting emails).
CREATE PROCEDURE [auth].[AppUser_Erase]
    @UserId INT,
    @Now    DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Email NVARCHAR(256) = (SELECT [Email] FROM [auth].[AppUser] WHERE [UserId] = @UserId);

    DELETE FROM [auth].[EmailChange] WHERE [UserId] = @UserId;
    DELETE FROM [auth].[LoginCode] WHERE [Email] = @Email;
    DELETE FROM [ops].[EmailOutbox] WHERE [ToAddress] = @Email AND [Status] = 'P';

    UPDATE [auth].[AppUser]
    SET [Email] = N'deleted-' + LOWER(CONVERT(NVARCHAR(36), [PublicId])) + N'@deleted.invalid',
        [DisplayName] = NULL,
        [TenantId] = NULL,
        [Role] = 'owner',
        [DeletedUtc] = @Now,
        [EmailPrefsToken] = NULL
    WHERE [UserId] = @UserId;
END;
