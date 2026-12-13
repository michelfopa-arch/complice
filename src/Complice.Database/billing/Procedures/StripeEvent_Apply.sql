-- Applies one verified Stripe subscription event (AD-10). Returns Applied = 0 when the event was already
-- processed, is older than the state already stored, or names another business's customer.
-- Pass @TenantId NULL for events that are only recorded (not about a Complice subscription).
CREATE PROCEDURE [billing].[StripeEvent_Apply]
    @EventId              VARCHAR(100),
    @EventType            VARCHAR(100),
    @EventCreatedUtc      DATETIME2(0),
    @TenantId             INT          = NULL,
    @StripeCustomerId     VARCHAR(100) = NULL,
    @StripeSubscriptionId VARCHAR(100) = NULL,
    @PlanCode             VARCHAR(20)  = NULL,
    @Status               VARCHAR(30)  = NULL,
    @CurrentPeriodEndUtc  DATETIME2(0) = NULL,
    @CancelAtPeriodEnd    BIT          = 0,
    @BillingInterval      VARCHAR(5)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @BillingInterval NOT IN ('month', 'year') SET @BillingInterval = NULL;

    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM [billing].[StripeEvent] WITH (UPDLOCK, HOLDLOCK) WHERE [EventId] = @EventId)
    BEGIN
        COMMIT TRANSACTION;
        SELECT CAST(0 AS BIT) AS [Applied];
        RETURN;
    END;

    INSERT INTO [billing].[StripeEvent] ([EventId], [EventType], [TenantId]) VALUES (@EventId, @EventType, @TenantId);

    DECLARE @Applied BIT = 0;
    IF @TenantId IS NOT NULL AND EXISTS (SELECT 1 FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId)
    BEGIN
        DECLARE @KnownCustomer VARCHAR(100), @LastEventUtc DATETIME2(0), @HasRow BIT = 0;
        SELECT @KnownCustomer = [StripeCustomerId], @LastEventUtc = [LastEventUtc], @HasRow = 1
        FROM [billing].[Subscription] WITH (UPDLOCK, HOLDLOCK) WHERE [TenantId] = @TenantId;

        IF (@KnownCustomer IS NULL OR @KnownCustomer = @StripeCustomerId)
           AND (@LastEventUtc IS NULL OR @EventCreatedUtc >= @LastEventUtc)
        BEGIN
            -- Counted when a subscription becomes active (not when a late payment goes through), or is canceled (roadmap #19).
            DECLARE @OldStatus VARCHAR(30) = (SELECT [Status] FROM [billing].[Subscription] WHERE [TenantId] = @TenantId);
            DECLARE @JurisdictionCode CHAR(2) = (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId);
            IF @Status IN ('active', 'trialing') AND ISNULL(@OldStatus, '') NOT IN ('active', 'trialing', 'past_due', 'unpaid')
                EXEC [ops].[Usage_Count] @EventCode = 'subscription.started', @JurisdictionCode = @JurisdictionCode, @Detail = @PlanCode;
            ELSE IF @Status = 'canceled' AND ISNULL(@OldStatus, '') <> 'canceled'
                EXEC [ops].[Usage_Count] @EventCode = 'subscription.canceled', @JurisdictionCode = @JurisdictionCode, @Detail = @PlanCode;

            IF @HasRow = 1
                UPDATE [billing].[Subscription]
                SET [StripeCustomerId] = @StripeCustomerId, [StripeSubscriptionId] = @StripeSubscriptionId,
                    [PlanCode] = @PlanCode, [Status] = @Status, [CurrentPeriodEndUtc] = @CurrentPeriodEndUtc,
                    [CancelAtPeriodEnd] = @CancelAtPeriodEnd, [BillingInterval] = ISNULL(@BillingInterval, [BillingInterval]), [LastEventUtc] = @EventCreatedUtc, [UpdatedUtc] = SYSUTCDATETIME()
                WHERE [TenantId] = @TenantId;
            ELSE
                INSERT INTO [billing].[Subscription]
                    ([TenantId], [StripeCustomerId], [StripeSubscriptionId], [PlanCode], [Status], [CurrentPeriodEndUtc], [CancelAtPeriodEnd], [BillingInterval], [LastEventUtc])
                VALUES (@TenantId, @StripeCustomerId, @StripeSubscriptionId, @PlanCode, @Status, @CurrentPeriodEndUtc, @CancelAtPeriodEnd, @BillingInterval, @EventCreatedUtc);
            SET @Applied = 1;
        END;
    END;

    COMMIT TRANSACTION;
    SELECT @Applied AS [Applied];
END;
