-- The signed-in user as the app sees them: every procedure that signs someone in or refreshes the cookie returns this.
-- An accountant working on a client (AppUser.CurrentClientTenantId, roadmap #24) gets that business instead of their own,
-- with Role 'accountant' when the business has an owner, or 'owner' while it has none yet (the accountant set it up and
-- has not handed it over). ClientName is set only then, for the bar that says whose business is open.
-- HasPractice: the user has an accountant practice, so the menu shows its clients.
-- SessionVersion: the sign-in cookie carries it; a cookie with an older one is signed out (auth.AppUser_EndSessions).
-- Reads no tenant table, so it works on a connection without a business (Row-Level Security).
CREATE FUNCTION [auth].[fn_SignedInUser] (@UserId INT)
RETURNS TABLE
AS
RETURN
    SELECT u.[UserId], u.[PublicId], u.[Email], u.[DisplayName],
           COALESCE(c.[TenantId], u.[TenantId]) AS [TenantId],
           u.[PreferredCulture],
           CASE WHEN c.[TenantId] IS NULL THEN u.[Role] WHEN c.[HasOwner] = 1 THEN 'accountant' ELSE 'owner' END AS [Role],
           c.[ClientName],
           CAST(CASE WHEN EXISTS (SELECT 1 FROM [auth].[Practice] p WHERE p.[OwnerUserId] = u.[UserId]) THEN 1 ELSE 0 END AS BIT) AS [HasPractice],
           u.[SessionVersion]
    FROM [auth].[AppUser] u
    OUTER APPLY (
        SELECT pc.[TenantId], pc.[ClientName],
               CASE WHEN EXISTS (SELECT 1 FROM [auth].[AppUser] o
                                 WHERE o.[TenantId] = pc.[TenantId] AND o.[Role] = 'owner' AND o.[DeletedUtc] IS NULL)
                    THEN 1 ELSE 0 END AS [HasOwner]
        FROM [auth].[Practice] p
        JOIN [auth].[PracticeClient] pc ON pc.[PracticeId] = p.[PracticeId] AND pc.[RemovedUtc] IS NULL
        WHERE p.[OwnerUserId] = u.[UserId] AND pc.[TenantId] = u.[CurrentClientTenantId]
    ) c
    WHERE u.[UserId] = @UserId AND u.[DeletedUtc] IS NULL;
