-- Records a paid one-time purchase from its Stripe Checkout session. @TemplateCode NULL: every policy.
-- Safe to call twice for the same session (webhook and return page): returns 1 when recorded now, 0 when it
-- already was. Updates are included for 12 months after @PurchasedUtc.
-- Errors: 50024 TENANT_NOT_FOUND, 50100 TEMPLATE_NOT_FOUND (not a policy of the business's jurisdiction).
CREATE PROCEDURE [billing].[PolicyPurchase_Record]
    @TenantId                INT,
    @TemplateCode            VARCHAR(60) = NULL,
    @AmountCents             INT,
    @Currency                CHAR(3),
    @StripeCheckoutSessionId VARCHAR(200),
    @StripePaymentIntentId   VARCHAR(100) = NULL,
    @PurchasedUtc            DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @JurisdictionCode CHAR(2) = (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId);
    IF @JurisdictionCode IS NULL
        THROW 50024, N'TENANT_NOT_FOUND', 1;

    DECLARE @TemplateId INT = NULL;
    IF @TemplateCode IS NOT NULL
    BEGIN
        SET @TemplateId = (SELECT [TemplateId] FROM [rules].[Template] WHERE [JurisdictionCode] = @JurisdictionCode AND [TemplateCode] = @TemplateCode);
        IF @TemplateId IS NULL
            THROW 50100, N'TEMPLATE_NOT_FOUND', 1;
    END;

    IF EXISTS (SELECT 1 FROM [billing].[PolicyPurchase] WHERE [StripeCheckoutSessionId] = @StripeCheckoutSessionId)
    BEGIN
        SELECT CAST(0 AS BIT) AS [Recorded];
        RETURN;
    END;

    BEGIN TRY
        INSERT [billing].[PolicyPurchase] ([TenantId], [TemplateId], [AmountCents], [Currency], [StripeCheckoutSessionId],
                                           [StripePaymentIntentId], [PurchasedUtc], [UpdatesUntilUtc])
        VALUES (@TenantId, @TemplateId, @AmountCents, UPPER(@Currency), @StripeCheckoutSessionId,
                @StripePaymentIntentId, @PurchasedUtc, DATEADD(MONTH, 12, @PurchasedUtc));
        SELECT CAST(1 AS BIT) AS [Recorded];
    END TRY
    BEGIN CATCH
        -- The webhook and the return page recorded the same session at the same moment.
        IF ERROR_NUMBER() IN (2601, 2627) SELECT CAST(0 AS BIT) AS [Recorded];
        ELSE THROW;
    END CATCH;
END;
