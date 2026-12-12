-- A user deletes their own account (roadmap #13). The row stays, because business records point to it, but the email
-- and name are replaced and it can no longer sign in; the same address can sign up again as a new user.
-- An owner who still has a business must close it first (tenant.Tenant_Close does both).
-- Errors: 50090 CLOSE_BUSINESS_FIRST, 50093 USER_NOT_FOUND, 50097 REMOVE_CLIENTS_FIRST.
CREATE PROCEDURE [auth].[AppUser_Delete]
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @Email NVARCHAR(256), @TenantId INT, @Role VARCHAR(10);

    BEGIN TRANSACTION;

    SELECT @Email = [Email], @TenantId = [TenantId], @Role = [Role]
    FROM [auth].[AppUser] WITH (UPDLOCK)
    WHERE [UserId] = @UserId AND [DeletedUtc] IS NULL;

    IF @Email IS NULL
        THROW 50093, N'USER_NOT_FOUND', 1;
    IF @TenantId IS NOT NULL AND @Role = 'owner'
        THROW 50090, N'CLOSE_BUSINESS_FIRST', 1;

    EXEC [auth].[AppUser_Erase] @UserId = @UserId, @Now = @Now;

    COMMIT TRANSACTION;
END;
