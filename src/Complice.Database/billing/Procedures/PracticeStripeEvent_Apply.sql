-- Applies one verified Stripe event for an accountant practice's subscription (roadmap #24), like StripeEvent_Apply
-- for a business: once per event, never older than the state stored, never for another practice's customer.
-- Returns Applied = 0 otherwise.
CREATE PROCEDURE [billing].[PracticeStripeEvent_Apply]
    @EventId              VARCHAR(100),
    @EventType            VARCHAR(100),
    @EventCreatedUtc      DATETIME2(0),
    @PracticeId           INT,
    @StripeCustomerId     VARCHAR(100) = NULL,
    @StripeSubscriptionId VARCHAR(100) = NULL,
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
    INSERT INTO [billing].[StripeEvent] ([EventId], [EventType], [TenantId]) VALUES (@EventId, @EventType, NULL);

    DECLARE @Applied BIT = 0;
    IF EXISTS (SELECT 1 FROM [auth].[Practice] WHERE [PracticeId] = @PracticeId)
    BEGIN
        DECLARE @KnownCustomer VARCHAR(100), @LastEventUtc DATETIME2(0), @HasRow BIT = 0;
        SELECT @KnownCustomer = [StripeCustomerId], @LastEventUtc = [LastEventUtc], @HasRow = 1
        FROM [billing].[PracticeSubscription] WITH (UPDLOCK, HOLDLOCK) WHERE [PracticeId] = @PracticeId;
        IF (@KnownCustomer IS NULL OR @KnownCustomer = @StripeCustomerId)
           AND (@LastEventUtc IS NULL OR @EventCreatedUtc >= @LastEventUtc)
        BEGIN
            IF @HasRow = 1
                UPDATE [billing].[PracticeSubscription]
                SET [StripeCustomerId] = @StripeCustomerId, [StripeSubscriptionId] = @StripeSubscriptionId, [Status] = @Status,
                    [CurrentPeriodEndUtc] = @CurrentPeriodEndUtc, [CancelAtPeriodEnd] = @CancelAtPeriodEnd, [BillingInterval] = ISNULL(@BillingInterval, [BillingInterval]),
                    [LastEventUtc] = @EventCreatedUtc, [UpdatedUtc] = SYSUTCDATETIME()
                WHERE [PracticeId] = @PracticeId;
            ELSE
                INSERT INTO [billing].[PracticeSubscription]
                    ([PracticeId], [StripeCustomerId], [StripeSubscriptionId], [Status], [CurrentPeriodEndUtc], [CancelAtPeriodEnd], [BillingInterval], [LastEventUtc])
                VALUES (@PracticeId, @StripeCustomerId, @StripeSubscriptionId, @Status, @CurrentPeriodEndUtc, @CancelAtPeriodEnd, @BillingInterval, @EventCreatedUtc);
            SET @Applied = 1;
        END;
    END;
    COMMIT TRANSACTION;
    SELECT @Applied AS [Applied];
END;
