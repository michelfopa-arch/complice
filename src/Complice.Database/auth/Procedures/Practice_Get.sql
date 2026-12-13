-- The signed-in user's accountant practice (roadmap #24), its subscription and how many clients it has. No row if none.
-- HasOwnBusiness: the user also belongs to a business of their own, which "back to my business" opens.
CREATE PROCEDURE [auth].[Practice_Get]
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.[PracticeId], p.[Name], s.[StripeCustomerId], s.[Status], s.[CurrentPeriodEndUtc],
           COALESCE(s.[CancelAtPeriodEnd], 0) AS [CancelAtPeriodEnd], s.[BillingInterval],
           (SELECT COUNT(*) FROM [auth].[PracticeClient] pc WHERE pc.[PracticeId] = p.[PracticeId] AND pc.[RemovedUtc] IS NULL) AS [ClientCount],
           CAST(CASE WHEN u.[TenantId] IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS [HasOwnBusiness]
    FROM [auth].[Practice] p
    JOIN [auth].[AppUser] u ON u.[UserId] = p.[OwnerUserId]
    LEFT JOIN [billing].[PracticeSubscription] s ON s.[PracticeId] = p.[PracticeId]
    WHERE p.[OwnerUserId] = @UserId;
END;
