-- Whether the business bought @TemplateId once (on its own or with every policy), and until when new versions
-- are included. One row with UpdatesUntil NULL when not bought; refunded purchases do not count.
-- A version is covered when its PublishedOn is on or before CAST(UpdatesUntil AS DATE).
CREATE FUNCTION [billing].[fn_PolicyBought] (@TenantId INT, @TemplateId INT)
RETURNS TABLE
AS
RETURN
    SELECT MAX(p.[UpdatesUntilUtc]) AS [UpdatesUntil]
    FROM [billing].[PolicyPurchase] p
    WHERE p.[TenantId] = @TenantId AND p.[RefundedUtc] IS NULL
      AND (p.[TemplateId] = @TemplateId OR p.[TemplateId] IS NULL);
