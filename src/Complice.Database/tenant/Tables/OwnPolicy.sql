-- A policy the business wrote itself (roadmap #40), beside the Complice templates. Its text lives in its adoptions:
-- each save adds a tenant.AdoptedPolicy row with OwnPolicyId set and the title and body in each language, so
-- signatures, signing links, the binder and the export treat it like an adopted template. The app calls it "own-{OwnPolicyId}".
-- ObligationCode: the obligation the owner says it meets (a template's obligation in the business's province); saving
-- it then records that obligation as done. RemovedUtc: taken out of the policies in force; its rows stay as history.
CREATE TABLE [tenant].[OwnPolicy]
(
    [OwnPolicyId]     INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]        INT            NOT NULL,
    [ObligationCode]  VARCHAR(60)    NULL,
    [CreatedUtc]      DATETIME2(0)   NOT NULL CONSTRAINT [DF_OwnPolicy_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId] INT            NOT NULL,
    [RemovedUtc]      DATETIME2(0)   NULL,
    [RemovedByUserId] INT            NULL,
    CONSTRAINT [PK_OwnPolicy] PRIMARY KEY CLUSTERED ([OwnPolicyId]),
    CONSTRAINT [FK_OwnPolicy_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_OwnPolicy_CreatedBy] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_OwnPolicy_RemovedBy] FOREIGN KEY ([RemovedByUserId]) REFERENCES [auth].[AppUser] ([UserId])
);
GO

CREATE NONCLUSTERED INDEX [IX_OwnPolicy_Tenant] ON [tenant].[OwnPolicy] ([TenantId], [OwnPolicyId]);
