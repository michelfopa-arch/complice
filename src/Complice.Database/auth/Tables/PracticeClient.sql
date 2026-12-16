-- A business an accountant's practice works on (roadmap #24). A business has at most one accountant at a time.
-- AddedHow: created (the accountant set the business up) or invited (the business invited its accountant).
-- ClientName copies tenant.Tenant.LegalName (kept by TenantProfile_Save): the practice's list reads it without a
-- connection for each business. Not under Row-Level Security: the practice sees all its clients at once.
CREATE TABLE [auth].[PracticeClient]
(
    [PracticeClientId] INT            IDENTITY (1, 1) NOT NULL,
    [PracticeId]       INT            NOT NULL,
    [TenantId]         INT            NOT NULL,
    [ClientName]       NVARCHAR(200)  NOT NULL,
    [AddedHow]         VARCHAR(10)    NOT NULL,
    [AddedUtc]         DATETIME2(0)   NOT NULL CONSTRAINT [DF_PracticeClient_AddedUtc] DEFAULT (SYSUTCDATETIME()),
    [RemovedUtc]       DATETIME2(0)   NULL,
    CONSTRAINT [PK_PracticeClient] PRIMARY KEY CLUSTERED ([PracticeClientId]),
    CONSTRAINT [FK_PracticeClient_Practice] FOREIGN KEY ([PracticeId]) REFERENCES [auth].[Practice] ([PracticeId]),
    CONSTRAINT [FK_PracticeClient_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [CK_PracticeClient_AddedHow] CHECK ([AddedHow] IN ('created', 'invited'))
);
GO
-- One accountant per business at a time.
CREATE UNIQUE INDEX [UX_PracticeClient_Tenant] ON [auth].[PracticeClient] ([TenantId]) WHERE [RemovedUtc] IS NULL;
GO
CREATE INDEX [IX_PracticeClient_Practice] ON [auth].[PracticeClient] ([PracticeId]) INCLUDE ([TenantId], [RemovedUtc]);
GO

-- tenant.Tenant_Purge deletes a closed business's rows by TenantId, and deleting the business checks this column: without
-- this index both scanned (and locked) every business's rows, which made parallel purges deadlock (quality loop round 1).
CREATE INDEX [IX_PracticeClient_TenantId] ON [auth].[PracticeClient] ([TenantId]);
