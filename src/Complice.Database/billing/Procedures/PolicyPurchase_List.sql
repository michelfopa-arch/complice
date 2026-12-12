-- The business's one-time purchases, newest first, with the policy's titles (NULL TemplateCode: every policy).
CREATE PROCEDURE [billing].[PolicyPurchase_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT p.[PolicyPurchaseId], t.[TemplateCode], t.[TitleEn], t.[TitleFr], p.[AmountCents], p.[Currency],
           p.[PurchasedUtc], p.[UpdatesUntilUtc], p.[RefundedUtc]
    FROM [billing].[PolicyPurchase] p
    LEFT JOIN [rules].[Template] t ON t.[TemplateId] = p.[TemplateId]
    WHERE p.[TenantId] = @TenantId
    ORDER BY p.[PurchasedUtc] DESC, p.[PolicyPurchaseId] DESC;
END;
