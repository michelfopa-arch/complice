-- The people who sign in for a business, owner first, then its accountant (roadmap #24), then the pending invitations
-- (UserId NULL; Role is what the invitation is for: manager, owner or accountant).
CREATE PROCEDURE [auth].[TenantMember_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.[UserId], CAST(NULL AS INT) AS [InvitationId], u.[Email], u.[Role], u.[LastSignInUtc], CAST(NULL AS DATETIME2(0)) AS [ExpiresUtc],
           CASE u.[Role] WHEN 'owner' THEN 0 ELSE 2 END AS [Sort]
    FROM [auth].[AppUser] u
    WHERE u.[TenantId] = @TenantId
    UNION ALL
    SELECT u.[UserId], NULL, u.[Email], 'accountant', u.[LastSignInUtc], NULL, 1
    FROM [auth].[PracticeClient] pc
    JOIN [auth].[Practice] p ON p.[PracticeId] = pc.[PracticeId]
    JOIN [auth].[AppUser] u ON u.[UserId] = p.[OwnerUserId]
    WHERE pc.[TenantId] = @TenantId AND pc.[RemovedUtc] IS NULL
    UNION ALL
    SELECT NULL, i.[InvitationId], i.[Email], i.[Kind], NULL, i.[ExpiresUtc], 3
    FROM [auth].[Invitation] i
    WHERE i.[TenantId] = @TenantId AND i.[AcceptedUtc] IS NULL AND i.[RevokedUtc] IS NULL AND i.[ExpiresUtc] > SYSUTCDATETIME()
    ORDER BY [Sort], [UserId], [InvitationId];
END;
