-- An accountant opens one of their practice's clients (roadmap #24), or goes back to their own business (@TenantId NULL).
-- Returns the user, like AppUser_Get, for the new sign-in cookie. Errors: 50096 PRACTICE_REQUIRED (not a client).
CREATE PROCEDURE [auth].[Practice_Open]
    @UserId   INT,
    @TenantId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @TenantId IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM [auth].[Practice] p
        JOIN [auth].[PracticeClient] pc ON pc.[PracticeId] = p.[PracticeId] AND pc.[RemovedUtc] IS NULL
        WHERE p.[OwnerUserId] = @UserId AND pc.[TenantId] = @TenantId)
        THROW 50096, N'PRACTICE_REQUIRED', 1;
    UPDATE [auth].[AppUser] SET [CurrentClientTenantId] = @TenantId WHERE [UserId] = @UserId AND [DeletedUtc] IS NULL;
    SELECT f.[UserId], f.[PublicId], f.[Email], f.[DisplayName], f.[TenantId], f.[PreferredCulture], f.[Role], f.[ClientName], f.[HasPractice], f.[SessionVersion]
    FROM [auth].[fn_SignedInUser](@UserId) f;
END;
