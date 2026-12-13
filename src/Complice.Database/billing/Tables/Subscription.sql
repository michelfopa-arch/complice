-- A business's Stripe customer and subscription, mirrored from Stripe webhooks (AD-10).
-- Stripe is the source of truth; this copy lets features check the plan without calling Stripe.
-- LastEventUtc keeps an older webhook arriving late from overwriting a newer state.
CREATE TABLE [billing].[Subscription]
(
    [TenantId]             INT           NOT NULL,
    [StripeCustomerId]     VARCHAR(100)  NULL,
    [StripeSubscriptionId] VARCHAR(100)  NULL,
    [PlanCode]             VARCHAR(20)   NULL,
    [Status]               VARCHAR(30)   NULL,
    [CurrentPeriodEndUtc]  DATETIME2(0)  NULL,
    [CancelAtPeriodEnd]    BIT           NOT NULL CONSTRAINT [DF_Subscription_CancelAtPeriodEnd] DEFAULT (0),
    [LastEventUtc]         DATETIME2(0)  NULL,
    [UpdatedUtc]           DATETIME2(0)  NOT NULL CONSTRAINT [DF_Subscription_UpdatedUtc] DEFAULT (SYSUTCDATETIME()),
    -- 'month' or 'year' (roadmap #26), from the Stripe price; NULL before the first event that names it.
    [BillingInterval]      VARCHAR(5)    NULL,
    CONSTRAINT [PK_Subscription] PRIMARY KEY CLUSTERED ([TenantId]),
    CONSTRAINT [CK_Subscription_BillingInterval] CHECK ([BillingInterval] IS NULL OR [BillingInterval] IN ('month', 'year')),
    CONSTRAINT [FK_Subscription_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [CK_Subscription_PlanCode] CHECK ([PlanCode] IS NULL OR [PlanCode] IN ('essentials', 'plus'))
);
GO

CREATE UNIQUE NONCLUSTERED INDEX [UX_Subscription_StripeCustomerId]
    ON [billing].[Subscription] ([StripeCustomerId]) WHERE [StripeCustomerId] IS NOT NULL;
