-- What a business may use right now:
--   paid  = a Stripe subscription that is active, trialing or past due (Stripe is still retrying the card), its own or
--           its accountant practice's (roadmap #24: the $149 plan covers up to 25 client businesses);
--   trial = no paid subscription, created less than 14 days ago (every new business, no card asked);
--   free  = otherwise: the obligations list and one adopted policy.
-- RecommendedPlan follows the headcount answer: Plus from 25 employees, else Essentials.
CREATE FUNCTION [billing].[fn_Access] (@TenantId INT, @Now DATETIME2(0))
RETURNS TABLE
AS
RETURN
    SELECT
        CASE
            WHEN s.[Status] IN ('active', 'trialing', 'past_due') THEN 'paid'
            WHEN EXISTS (SELECT 1 FROM [auth].[PracticeClient] pc
                         JOIN [billing].[PracticeSubscription] ps ON ps.[PracticeId] = pc.[PracticeId]
                         WHERE pc.[TenantId] = t.[TenantId] AND pc.[RemovedUtc] IS NULL
                           AND ps.[Status] IN ('active', 'trialing', 'past_due')) THEN 'paid'
            WHEN t.[CreatedUtc] > DATEADD(DAY, -14, @Now) THEN 'trial'
            ELSE 'free'
        END AS [Access],
        DATEADD(DAY, 14, t.[CreatedUtc]) AS [TrialEndsUtc],
        CASE WHEN a.[OptionCode] IN ('n25_49', 'n50_99', 'n100_plus') THEN 'plus' ELSE 'essentials' END AS [RecommendedPlan]
    FROM [tenant].[Tenant] t
    LEFT JOIN [billing].[Subscription] s ON s.[TenantId] = t.[TenantId]
    LEFT JOIN [tenant].[TenantProfileAnswer] a ON a.[TenantId] = t.[TenantId] AND a.[QuestionCode] = 'headcount'
    WHERE t.[TenantId] = @TenantId;
