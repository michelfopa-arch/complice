-- The business's plan and subscription, for the billing page and feature checks (no row if not found).
-- IsTest: a test business (roadmap #116), which cannot start a payment.
-- CoveredBy: the accountant practice whose subscription pays for this business (roadmap #24), else NULL.
CREATE PROCEDURE [billing].[Plan_Get]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT (SELECT t.[IsTest] FROM [tenant].[Tenant] t WHERE t.[TenantId] = @TenantId) AS [IsTest],
           a.[Access], a.[TrialEndsUtc], a.[RecommendedPlan],
           s.[PlanCode], s.[Status], s.[CurrentPeriodEndUtc], COALESCE(s.[CancelAtPeriodEnd], 0) AS [CancelAtPeriodEnd],
           s.[StripeCustomerId], s.[BillingInterval],
           (SELECT TOP (1) p.[Name]
            FROM [auth].[PracticeClient] pc
            JOIN [auth].[Practice] p ON p.[PracticeId] = pc.[PracticeId]
            JOIN [billing].[PracticeSubscription] ps ON ps.[PracticeId] = p.[PracticeId]
            WHERE pc.[TenantId] = @TenantId AND pc.[RemovedUtc] IS NULL
              AND ps.[Status] IN ('active', 'trialing', 'past_due')) AS [CoveredBy]
    FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) a
    LEFT JOIN [billing].[Subscription] s ON s.[TenantId] = @TenantId;
END;
