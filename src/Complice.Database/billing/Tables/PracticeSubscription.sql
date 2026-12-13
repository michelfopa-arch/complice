-- An accountant practice's Stripe customer and subscription ($149 a month, roadmap #24), mirrored from Stripe webhooks
-- like billing.Subscription. While it is active, trialing or past due, every client of the practice is paid (fn_Access).
CREATE TABLE [billing].[PracticeSubscription]
(
    [PracticeId]           INT           NOT NULL,
    [StripeCustomerId]     VARCHAR(100)  NULL,
    [StripeSubscriptionId] VARCHAR(100)  NULL,
    [Status]               VARCHAR(30)   NULL,
    [CurrentPeriodEndUtc]  DATETIME2(0)  NULL,
    [CancelAtPeriodEnd]    BIT           NOT NULL CONSTRAINT [DF_PracticeSubscription_CancelAtPeriodEnd] DEFAULT (0),
    [LastEventUtc]         DATETIME2(0)  NULL,
    [UpdatedUtc]           DATETIME2(0)  NOT NULL CONSTRAINT [DF_PracticeSubscription_UpdatedUtc] DEFAULT (SYSUTCDATETIME()),
    -- 'month' or 'year' (roadmap #26), from the Stripe price; NULL before the first event that names it.
    [BillingInterval]      VARCHAR(5)    NULL,
    CONSTRAINT [PK_PracticeSubscription] PRIMARY KEY CLUSTERED ([PracticeId]),
    CONSTRAINT [CK_PracticeSubscription_BillingInterval] CHECK ([BillingInterval] IS NULL OR [BillingInterval] IN ('month', 'year')),
    CONSTRAINT [FK_PracticeSubscription_Practice] FOREIGN KEY ([PracticeId]) REFERENCES [auth].[Practice] ([PracticeId])
);
GO
CREATE UNIQUE NONCLUSTERED INDEX [UX_PracticeSubscription_StripeCustomerId]
    ON [billing].[PracticeSubscription] ([StripeCustomerId]) WHERE [StripeCustomerId] IS NOT NULL;
