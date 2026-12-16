-- The terms of use accepted before using the app (Director decision 2026-12-16): a person who signs in (owner, manager,
-- accountant, operator) ticks "I accept the terms of use" after four short points (a document management tool for HR,
-- not a law firm, no guarantee of compliance, the employer stays responsible), once per version of the terms. Employees
-- and subcontractors who use links never sign in and are never asked. One row per acceptance, kept as evidence.
-- TermsVersion is the date of the terms then in force (Complice.Web.Legal.LegalInfo.TermsVersion), Culture the language
-- of the text shown, JurisdictionCode the province site it was shown on (the terms name the province).
-- TenantId is the person's own business then (Row-Level Security, purged with it). It is NULL when they had none yet,
-- as when an owner signs up (the business is set up just after) or an accountant has only a practice: like the
-- accountant plan's billing.PurchaseAcceptance rows, those are seen by the operator only; UserId leads to the business.
-- No IP address: the privacy policy keeps IP addresses in memory only (signatures excepted), and
-- billing.PurchaseAcceptance keeps none either.
-- auth.AppUser.TermsVersion holds the latest version accepted, which the app checks (this table is under RLS).
CREATE TABLE [auth].[TermsAcceptance]
(
    [TermsAcceptanceId] INT           IDENTITY (1, 1) NOT NULL,
    [TenantId]          INT           NULL,
    [UserId]            INT           NOT NULL,
    [TermsVersion]      VARCHAR(20)   NOT NULL,
    [Culture]           CHAR(2)       NOT NULL,
    [JurisdictionCode]  CHAR(2)       NOT NULL,
    [AcceptedUtc]       DATETIME2(0)  NOT NULL CONSTRAINT [DF_TermsAcceptance_AcceptedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_TermsAcceptance] PRIMARY KEY CLUSTERED ([TermsAcceptanceId]),
    CONSTRAINT [UQ_TermsAcceptance_UserVersion] UNIQUE ([UserId], [TermsVersion]),
    CONSTRAINT [FK_TermsAcceptance_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_TermsAcceptance_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_TermsAcceptance_Culture] CHECK ([Culture] IN ('en', 'fr')),
    CONSTRAINT [CK_TermsAcceptance_Jurisdiction] CHECK ([JurisdictionCode] IN ('ON', 'QC'))
);
GO

CREATE INDEX [IX_TermsAcceptance_Tenant] ON [auth].[TermsAcceptance] ([TenantId]) WHERE [TenantId] IS NOT NULL;
