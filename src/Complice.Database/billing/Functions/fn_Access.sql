-- What a business may use right now:
--   paid  = a Stripe subscription that is active, trialing or past due (Stripe is still retrying the card), its own or
--           its accountant practice's (roadmap #24: the $149 plan covers up to 25 client businesses);
--   trial = no paid subscription, before TrialEndsUtc: 14 days after the business was created (every new business,
--           no card asked), or later when the operator extended the trial (ops.TrialExtension, roadmap #56);
--   free  = otherwise: the obligations list and one adopted policy.
-- A test business (roadmap #116) is always on its trial, with 14 days left, and never paid.
-- RecommendedPlan follows the headcount answer: Plus from 25 employees, else Essentials.
CREATE FUNCTION [billing].[fn_Access] (@TenantId INT, @Now DATETIME2(0))
RETURNS TABLE
AS
RETURN
    SELECT
        CASE
            WHEN t.[IsTest] = 1 THEN 'trial'
            WHEN s.[Status] IN ('active', 'trialing', 'past_due') THEN 'paid'
            WHEN EXISTS (SELECT 1 FROM [auth].[PracticeClient] pc
                         JOIN [billing].[PracticeSubscription] ps ON ps.[PracticeId] = pc.[PracticeId]
                         WHERE pc.[TenantId] = t.[TenantId] AND pc.[RemovedUtc] IS NULL
                           AND ps.[Status] IN ('active', 'trialing', 'past_due')) THEN 'paid'
            WHEN e.[TrialEndsUtc] > @Now THEN 'trial'
            ELSE 'free'
        END AS [Access],
        e.[TrialEndsUtc],
        CASE WHEN a.[OptionCode] IN ('n25_49', 'n50_99', 'n100_plus') THEN 'plus' ELSE 'essentials' END AS [RecommendedPlan]
    FROM [tenant].[Tenant] t
    CROSS APPLY (
        SELECT CASE WHEN t.[IsTest] = 1 THEN DATEADD(DAY, 14, @Now)
                    WHEN x.[ExtendedUtc] > DATEADD(DAY, 14, t.[CreatedUtc]) THEN x.[ExtendedUtc]
                    ELSE DATEADD(DAY, 14, t.[CreatedUtc]) END AS [TrialEndsUtc]
        FROM (SELECT MAX(te.[TrialEndsUtc]) AS [ExtendedUtc] FROM [ops].[TrialExtension] te WHERE te.[TenantId] = t.[TenantId]) x
    ) e
    LEFT JOIN [billing].[Subscription] s ON s.[TenantId] = t.[TenantId]
    LEFT JOIN [tenant].[TenantProfileAnswer] a ON a.[TenantId] = t.[TenantId] AND a.[QuestionCode] = 'headcount'
    WHERE t.[TenantId] = @TenantId;
