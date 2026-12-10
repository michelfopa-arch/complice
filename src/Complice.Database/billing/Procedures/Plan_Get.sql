-- The business's plan and subscription, for the billing page and feature checks (no row if not found).
CREATE PROCEDURE [billing].[Plan_Get]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT a.[Access], a.[TrialEndsUtc], a.[RecommendedPlan],
           s.[PlanCode], s.[Status], s.[CurrentPeriodEndUtc], COALESCE(s.[CancelAtPeriodEnd], 0) AS [CancelAtPeriodEnd],
           s.[StripeCustomerId]
    FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) a
    LEFT JOIN [billing].[Subscription] s ON s.[TenantId] = @TenantId;
END;
