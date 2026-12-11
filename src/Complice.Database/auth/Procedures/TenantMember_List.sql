-- The people who sign in for a business, owner first, then the pending invitations (UserId NULL).
CREATE PROCEDURE [auth].[TenantMember_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT u.[UserId], CAST(NULL AS INT) AS [InvitationId], u.[Email], u.[Role], u.[LastSignInUtc], CAST(NULL AS DATETIME2(0)) AS [ExpiresUtc]
    FROM [auth].[AppUser] u
    WHERE u.[TenantId] = @TenantId
    UNION ALL
    SELECT NULL, i.[InvitationId], i.[Email], 'manager', NULL, i.[ExpiresUtc]
    FROM [auth].[Invitation] i
    WHERE i.[TenantId] = @TenantId AND i.[AcceptedUtc] IS NULL AND i.[RevokedUtc] IS NULL AND i.[ExpiresUtc] > SYSUTCDATETIME()
    ORDER BY [InvitationId], [Role] DESC, [UserId];
END;
