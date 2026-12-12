-- The businesses the user's practice works on (roadmap #24), by name. OwnerEmail NULL: not handed over yet.
-- IsOpen: the one the user is working on now.
CREATE PROCEDURE [auth].[PracticeClient_List]
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT pc.[TenantId], pc.[ClientName], pc.[AddedHow], pc.[AddedUtc],
           (SELECT TOP (1) o.[Email] FROM [auth].[AppUser] o
            WHERE o.[TenantId] = pc.[TenantId] AND o.[Role] = 'owner' AND o.[DeletedUtc] IS NULL) AS [OwnerEmail],
           (SELECT TOP (1) i.[Email] FROM [auth].[Invitation] i
            WHERE i.[TenantId] = pc.[TenantId] AND i.[Kind] = 'owner'
              AND i.[AcceptedUtc] IS NULL AND i.[RevokedUtc] IS NULL AND i.[ExpiresUtc] > SYSUTCDATETIME()) AS [InvitedOwnerEmail],
           CAST(CASE WHEN u.[CurrentClientTenantId] = pc.[TenantId] THEN 1 ELSE 0 END AS BIT) AS [IsOpen]
    FROM [auth].[Practice] p
    JOIN [auth].[AppUser] u ON u.[UserId] = p.[OwnerUserId]
    JOIN [auth].[PracticeClient] pc ON pc.[PracticeId] = p.[PracticeId] AND pc.[RemovedUtc] IS NULL
    WHERE p.[OwnerUserId] = @UserId
    ORDER BY pc.[ClientName], pc.[TenantId];
END;
