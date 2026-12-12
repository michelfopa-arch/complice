-- A purchase refunded in Stripe (charge.refunded, fully refunded) stops counting. Returns the rows changed.
CREATE PROCEDURE [billing].[PolicyPurchase_Refund]
    @TenantId              INT,
    @StripePaymentIntentId VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [billing].[PolicyPurchase]
    SET [RefundedUtc] = SYSUTCDATETIME()
    WHERE [TenantId] = @TenantId AND [StripePaymentIntentId] = @StripePaymentIntentId AND [RefundedUtc] IS NULL;

    SELECT @@ROWCOUNT AS [Refunded];
END;
