-- What the buyer accepted before each purchase (director decision 2026-12-13): before any Stripe Checkout starts, the
-- signed-in person ticks "information and tools, not legal advice; I check the documents fit my business; I accept the
-- terms". One row per Checkout started, kept as evidence. TermsVersion is the date of the terms then in force
-- (Complice.Web.Legal.LegalInfo.Updated), Culture the language of the text shown.
-- A business's purchase carries its TenantId (Row-Level Security, exported with the business's data). The accountant
-- plan belongs to a practice, not a business: TenantId NULL and PracticeId set; those rows are seen by the operator only.
CREATE TABLE [billing].[PurchaseAcceptance]
(
    [PurchaseAcceptanceId] INT           IDENTITY (1, 1) NOT NULL,
    [TenantId]             INT           NULL,
    [PracticeId]           INT           NULL,
    [UserId]               INT           NOT NULL,
    [Kind]                 VARCHAR(30)   NOT NULL,
    [Item]                 VARCHAR(100)  NULL,
    [TermsVersion]         VARCHAR(20)   NOT NULL,
    [Culture]              CHAR(2)       NOT NULL,
    [AcceptedUtc]          DATETIME2(0)  NOT NULL CONSTRAINT [DF_PurchaseAcceptance_AcceptedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PurchaseAcceptance] PRIMARY KEY CLUSTERED ([PurchaseAcceptanceId]),
    CONSTRAINT [FK_PurchaseAcceptance_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_PurchaseAcceptance_Practice] FOREIGN KEY ([PracticeId]) REFERENCES [auth].[Practice] ([PracticeId]),
    CONSTRAINT [FK_PurchaseAcceptance_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_PurchaseAcceptance_Owner] CHECK (([TenantId] IS NULL AND [PracticeId] IS NOT NULL) OR ([TenantId] IS NOT NULL AND [PracticeId] IS NULL)),
    CONSTRAINT [CK_PurchaseAcceptance_Kind] CHECK ([Kind] IN ('subscription', 'policy_once', 'all_policies_once', 'accountant_plan')),
    CONSTRAINT [CK_PurchaseAcceptance_Culture] CHECK ([Culture] IN ('en', 'fr'))
);
GO

CREATE INDEX [IX_PurchaseAcceptance_Tenant] ON [billing].[PurchaseAcceptance] ([TenantId]) WHERE [TenantId] IS NOT NULL;
GO

CREATE INDEX [IX_PurchaseAcceptance_Practice] ON [billing].[PurchaseAcceptance] ([PracticeId]) WHERE [PracticeId] IS NOT NULL;
