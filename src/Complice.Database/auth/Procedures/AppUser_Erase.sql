-- Shared by AppUser_Delete and tenant.Tenant_Close: replaces the user's email and name, detaches them from any
-- business and removes what was tied to the old address (pending email changes, sign-in codes, waiting emails).
-- Errors: 50097 REMOVE_CLIENTS_FIRST (the user still has clients in their accountant practice, roadmap #24).
CREATE PROCEDURE [auth].[AppUser_Erase]
    @UserId INT,
    @Now    DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Email NVARCHAR(256) = (SELECT [Email] FROM [auth].[AppUser] WHERE [UserId] = @UserId);
    -- An accountant hands over or removes their clients first: the businesses would lose the only person who opens them.
    IF EXISTS (SELECT 1 FROM [auth].[Practice] p JOIN [auth].[PracticeClient] pc ON pc.[PracticeId] = p.[PracticeId]
               WHERE p.[OwnerUserId] = @UserId AND pc.[RemovedUtc] IS NULL)
        THROW 50097, N'REMOVE_CLIENTS_FIRST', 1;

    DELETE FROM [auth].[EmailChange] WHERE [UserId] = @UserId;
    DELETE FROM [auth].[LoginCode] WHERE [Email] = @Email;
    DELETE FROM [ops].[EmailOutbox] WHERE [ToAddress] = @Email AND [Status] = 'P';

    UPDATE [auth].[AppUser]
    SET [Email] = N'deleted-' + LOWER(CONVERT(NVARCHAR(36), [PublicId])) + N'@deleted.invalid',
        [DisplayName] = NULL,
        [TenantId] = NULL,
        [CurrentClientTenantId] = NULL,
        [Role] = 'owner',
        [DeletedUtc] = @Now,
        [EmailPrefsToken] = NULL
    WHERE [UserId] = @UserId;
END;
