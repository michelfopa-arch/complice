-- Policies bought once, without a subscription (roadmap #23, decided 2026-12-12): one policy ($49) or every
-- policy of the business's jurisdiction (TemplateId NULL, $99). A purchase lets a free-plan business adopt that
-- policy, and any new version published up to 12 months after buying (UpdatesUntilUtc). Recorded from the Stripe
-- Checkout session (webhook or the return page), once per session. RefundedUtc: refunded in Stripe, no longer counts.
CREATE TABLE [billing].[PolicyPurchase]
(
    [PolicyPurchaseId]        INT           IDENTITY (1, 1) NOT NULL,
    [TenantId]                INT           NOT NULL,
    [TemplateId]              INT           NULL,
    [AmountCents]             INT           NOT NULL,
    [Currency]                CHAR(3)       NOT NULL,
    [StripeCheckoutSessionId] VARCHAR(200)  NOT NULL,
    [StripePaymentIntentId]   VARCHAR(100)  NULL,
    [PurchasedUtc]            DATETIME2(0)  NOT NULL,
    [UpdatesUntilUtc]         DATETIME2(0)  NOT NULL,
    [RefundedUtc]             DATETIME2(0)  NULL,
    CONSTRAINT [PK_PolicyPurchase] PRIMARY KEY CLUSTERED ([PolicyPurchaseId]),
    CONSTRAINT [UQ_PolicyPurchase_Session] UNIQUE ([StripeCheckoutSessionId]),
    CONSTRAINT [FK_PolicyPurchase_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_PolicyPurchase_Template] FOREIGN KEY ([TemplateId]) REFERENCES [rules].[Template] ([TemplateId]),
    CONSTRAINT [CK_PolicyPurchase_Amount] CHECK ([AmountCents] >= 0)
);
GO

CREATE INDEX [IX_PolicyPurchase_Tenant] ON [billing].[PolicyPurchase] ([TenantId], [TemplateId]);
