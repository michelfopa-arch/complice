-- Where customers come from and how many go on (roadmap #57), for the admin page. Counts the businesses that signed
-- up themselves (not the clients an accountant set up, not the test businesses of roadmap #116) in the last @Months calendar months (UTC) of CreatedUtc.
--   Activated: adopted a first policy (a template or their own) before their trial ended.
--   Paid:      took a subscription at some point (a Stripe subscription id that got past "incomplete"), even if it
--              has since been cancelled.
-- Result 1: one row per month, newest first (months without sign-ups are left out).
-- Result 2: one row per answer to "How did you hear about Complice?" (NULL = not answered), most sign-ups first.
-- Reads every business: call it on the operator connection (AD-23).
CREATE PROCEDURE [ops].[Admin_Funnel]
    @Months INT = 12
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @From DATETIME2(0) = DATEADD(MONTH, 1 - @Months, DATEFROMPARTS(YEAR(@Now), MONTH(@Now), 1));

    DECLARE @SignUps TABLE ([TenantId] INT PRIMARY KEY, [Month] DATE NOT NULL, [HeardFrom] VARCHAR(20) NULL,
                            [Activated] BIT NOT NULL, [Paid] BIT NOT NULL);
    INSERT INTO @SignUps ([TenantId], [Month], [HeardFrom], [Activated], [Paid])
    SELECT t.[TenantId], DATEFROMPARTS(YEAR(t.[CreatedUtc]), MONTH(t.[CreatedUtc]), 1), t.[HeardFrom],
        CASE WHEN EXISTS (SELECT 1 FROM [tenant].[AdoptedPolicy] p
                          WHERE p.[TenantId] = t.[TenantId] AND p.[AdoptedUtc] <= a.[TrialEndsUtc]) THEN 1 ELSE 0 END,
        CASE WHEN EXISTS (SELECT 1 FROM [billing].[Subscription] s
                          WHERE s.[TenantId] = t.[TenantId] AND s.[StripeSubscriptionId] IS NOT NULL
                            AND s.[Status] IS NOT NULL AND s.[Status] NOT IN ('incomplete', 'incomplete_expired')) THEN 1 ELSE 0 END
    FROM [tenant].[Tenant] t
    CROSS APPLY [billing].[fn_Access](t.[TenantId], @Now) a
    WHERE t.[CreatedUtc] >= @From AND t.[IsTest] = 0
      AND NOT EXISTS (SELECT 1 FROM [auth].[PracticeClient] pc WHERE pc.[TenantId] = t.[TenantId] AND pc.[AddedHow] = 'created');

    SELECT [Month], COUNT(*) AS [SignUps], SUM(CAST([Activated] AS INT)) AS [Activated], SUM(CAST([Paid] AS INT)) AS [Paid]
    FROM @SignUps
    GROUP BY [Month]
    ORDER BY [Month] DESC;

    SELECT [HeardFrom], COUNT(*) AS [SignUps], SUM(CAST([Activated] AS INT)) AS [Activated], SUM(CAST([Paid] AS INT)) AS [Paid]
    FROM @SignUps
    GROUP BY [HeardFrom]
    ORDER BY COUNT(*) DESC, [HeardFrom];
END;
