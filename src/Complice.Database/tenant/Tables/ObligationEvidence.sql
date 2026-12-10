-- What a business recorded about an obligation: done (with the date it was done) or not done.
-- Insert-only (AD-7): no procedure updates or deletes a row. Undoing is a new row with IsDone = 0.
-- The latest row of an obligation code gives its status. ObligationId is the exact rule version
-- that was in force, so a later law change shows as "rule changed".
CREATE TABLE [tenant].[ObligationEvidence]
(
    [EvidenceId]       INT             IDENTITY (1, 1) NOT NULL,
    [TenantId]         INT             NOT NULL,
    [ObligationId]     INT             NOT NULL,
    [IsDone]           BIT             NOT NULL,
    [CompletedOn]      DATE            NULL,
    [Note]             NVARCHAR(500)   NULL,
    [RecordedUtc]      DATETIME2(0)    NOT NULL CONSTRAINT [DF_ObligationEvidence_RecordedUtc] DEFAULT (SYSUTCDATETIME()),
    [RecordedByUserId] INT             NOT NULL,
    CONSTRAINT [PK_ObligationEvidence] PRIMARY KEY CLUSTERED ([EvidenceId]),
    CONSTRAINT [FK_ObligationEvidence_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_ObligationEvidence_Obligation] FOREIGN KEY ([ObligationId]) REFERENCES [rules].[Obligation] ([ObligationId]),
    CONSTRAINT [FK_ObligationEvidence_AppUser] FOREIGN KEY ([RecordedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_ObligationEvidence_CompletedOn] CHECK (([IsDone] = 1 AND [CompletedOn] IS NOT NULL) OR ([IsDone] = 0 AND [CompletedOn] IS NULL))
);
GO

CREATE NONCLUSTERED INDEX [IX_ObligationEvidence_Tenant] ON [tenant].[ObligationEvidence] ([TenantId], [ObligationId], [EvidenceId]);
