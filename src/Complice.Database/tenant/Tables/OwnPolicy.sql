-- A policy the business wrote itself (roadmap #40), beside the Complice templates. Its text lives in its adoptions:
-- each save adds a tenant.AdoptedPolicy row with OwnPolicyId set and the title and body in each language, so
-- signatures, signing links, the binder and the export treat it like an adopted template. The app calls it "own-{OwnPolicyId}".
-- ObligationCode: the obligation the owner says it meets (a template's obligation in the business's province); saving
-- it then records that obligation as done. RemovedUtc: taken out of the policies in force; its rows stay as history.
-- ReviewMonths (roadmap #108): when the owner chose to review it, counted from the date of its latest adoption: 12 (the
-- default), 24, or 0 for no reminder. A setting, updated in place; saving a new version (a new adoption) resets the date.
CREATE TABLE [tenant].[OwnPolicy]
(
    [OwnPolicyId]     INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]        INT            NOT NULL,
    [ObligationCode]  VARCHAR(60)    NULL,
    [CreatedUtc]      DATETIME2(0)   NOT NULL CONSTRAINT [DF_OwnPolicy_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId] INT            NOT NULL,
    [RemovedUtc]      DATETIME2(0)   NULL,
    [RemovedByUserId] INT            NULL,
    [ReviewMonths]    TINYINT        NOT NULL CONSTRAINT [DF_OwnPolicy_ReviewMonths] DEFAULT (12),
    CONSTRAINT [PK_OwnPolicy] PRIMARY KEY CLUSTERED ([OwnPolicyId]),
    CONSTRAINT [FK_OwnPolicy_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_OwnPolicy_CreatedBy] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_OwnPolicy_RemovedBy] FOREIGN KEY ([RemovedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_OwnPolicy_ReviewMonths] CHECK ([ReviewMonths] IN (0, 12, 24))
);
GO

CREATE NONCLUSTERED INDEX [IX_OwnPolicy_Tenant] ON [tenant].[OwnPolicy] ([TenantId], [OwnPolicyId]);
