-- Stripe webhook events already processed, so a retried delivery is applied only once (AD-10).
-- Not under Row-Level Security: checked before the business is known. Holds no card or personal data.
CREATE TABLE [billing].[StripeEvent]
(
    [EventId]     VARCHAR(100)  NOT NULL,
    [EventType]   VARCHAR(100)  NOT NULL,
    [TenantId]    INT           NULL,
    [ReceivedUtc] DATETIME2(0)  NOT NULL CONSTRAINT [DF_StripeEvent_ReceivedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_StripeEvent] PRIMARY KEY CLUSTERED ([EventId])
);
