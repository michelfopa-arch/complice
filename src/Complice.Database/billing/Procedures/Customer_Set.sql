-- Remembers the Stripe customer created for the business before its first checkout.
CREATE PROCEDURE [billing].[Customer_Set]
    @TenantId         INT,
    @StripeCustomerId VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId)
        THROW 50024, N'TENANT_NOT_FOUND', 1;

    MERGE [billing].[Subscription] AS target
    USING (SELECT @TenantId AS [TenantId]) AS source ON target.[TenantId] = source.[TenantId]
    WHEN MATCHED THEN UPDATE SET [StripeCustomerId] = @StripeCustomerId, [UpdatedUtc] = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT ([TenantId], [StripeCustomerId]) VALUES (@TenantId, @StripeCustomerId);
END;
