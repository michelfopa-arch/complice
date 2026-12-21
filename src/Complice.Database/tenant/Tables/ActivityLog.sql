-- Who did what and when in a business (roadmap #45), chained so that a changed, deleted or reordered entry shows
-- (roadmap #93, docs/design/proof-that-holds-up.md). Insert-only: only tenant.Activity_Record inserts, only
-- tenant.Tenant_Purge deletes. Action is a code (text comes from the resx); Detail holds codes or short values, never
-- free text a user typed into a confidential register. No IP address or browser: the signature keeps those.
-- The only update: tenant.ActivityLog_EraseDetails blanks Detail and sets ErasedBySeq (Law 25; see
-- docs/design/journal-erasure-2026-12-21.md).
-- Chain (canonical form v1, Complice.Core.Proof.ProofChain):
--   Seq         1, 2, 3... per business, no gaps (ops.ProofChainHead holds the last one).
--   RecordId    the proof row the entry records: AcknowledgmentId (policy.signed), PaperSignatureId (paper.recorded,
--               paper.removed) or AdoptedPolicyId (policy.adopted, policy.updated); NULL for other actions.
--   RecordHash  SHA-256 of that row's canonical form when the entry was written (tenant.fn_ProofRecord).
--   PayloadHash SHA-256 of the entry's own canonical form (every column below except the chain columns and ActivityId).
--   PrevHash    EntryHash of entry Seq - 1; 32 zero bytes for Seq 1.
--   EntryHash   SHA-256(PrevHash + Seq as 4 bytes big-endian + PayloadHash).
--   ErasedBySeq the Seq of the 'details.erased' entry that blanked this entry's Detail; not hashed itself: that entry's
--               RecordHash fingerprints what is left of every entry it erased.
CREATE TABLE [tenant].[ActivityLog]
(
    [ActivityId]      BIGINT        IDENTITY (1, 1) NOT NULL,
    [TenantId]        INT           NOT NULL,
    [OccurredUtc]     DATETIME2(0)  NOT NULL CONSTRAINT [DF_ActivityLog_OccurredUtc] DEFAULT (SYSUTCDATETIME()),
    [ActorKind]       VARCHAR(10)   NOT NULL,
    [ActorUserId]     INT           NULL,   -- owner, manager, accountant, operator
    [ActorEmployeeId] INT           NULL,   -- employee acting through a link
    [Action]          VARCHAR(40)   NOT NULL,  -- 'policy.adopted', 'policy.signed', ...
    [SubjectKind]     VARCHAR(20)   NULL,   -- 'adopted_policy', 'employee', 'paper_signature', ...
    [SubjectId]       INT           NULL,   -- id of that row, for the link in the app
    [EmployeeId]      INT           NULL,   -- the employee the action is about (filter "everything about Bea")
    [Detail]          NVARCHAR(400) NULL,   -- e.g. 'harassment_policy v2026.2 fr', 'email 3', '3d'
    [RecordId]        INT           NULL,
    -- policy.signed only: 1 when the signing browser was also signed in to Complice as a user of this business (the
    -- employer's account was open on that device), 0 when not; NULL for every other action (Director, 2026-12-15).
    [EmployerSignedIn] BIT          NULL,
    [Seq]             INT           NOT NULL,
    [RecordHash]      BINARY(32)    NULL,
    [PayloadHash]     BINARY(32)    NOT NULL,
    [PrevHash]        BINARY(32)    NOT NULL,
    [EntryHash]       BINARY(32)    NOT NULL,
    [ErasedBySeq]     INT           NULL,
    CONSTRAINT [PK_ActivityLog] PRIMARY KEY CLUSTERED ([ActivityId]),
    CONSTRAINT [UQ_ActivityLog_Seq] UNIQUE ([TenantId], [Seq]),
    CONSTRAINT [FK_ActivityLog_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_ActivityLog_ActorUser] FOREIGN KEY ([ActorUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_ActivityLog_ActorEmployee] FOREIGN KEY ([ActorEmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_ActivityLog_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [CK_ActivityLog_ActorKind] CHECK ([ActorKind] IN ('owner', 'manager', 'accountant', 'employee', 'system', 'operator')),
    CONSTRAINT [CK_ActivityLog_Actor] CHECK (
        ([ActorKind] IN ('owner', 'manager', 'accountant') AND [ActorUserId] IS NOT NULL AND [ActorEmployeeId] IS NULL)
        OR ([ActorKind] = 'employee' AND [ActorEmployeeId] IS NOT NULL AND [ActorUserId] IS NULL)
        OR ([ActorKind] IN ('system', 'operator') AND [ActorEmployeeId] IS NULL)),
    CONSTRAINT [CK_ActivityLog_Seq] CHECK ([Seq] >= 1),
    CONSTRAINT [CK_ActivityLog_Erased] CHECK ([ErasedBySeq] IS NULL OR ([ErasedBySeq] > [Seq] AND [Detail] IS NULL))
);
GO

CREATE NONCLUSTERED INDEX [IX_ActivityLog_Tenant] ON [tenant].[ActivityLog] ([TenantId], [ActivityId] DESC);
GO

CREATE NONCLUSTERED INDEX [IX_ActivityLog_Employee] ON [tenant].[ActivityLog] ([TenantId], [EmployeeId], [ActivityId] DESC) WHERE [EmployeeId] IS NOT NULL;
GO

-- For the foreign keys: deleting an employee or a user (tests, the closing purge) checks the journal by these columns;
-- without an index each check scans the table and locks other businesses' entries (deadlocks under load).
CREATE NONCLUSTERED INDEX [IX_ActivityLog_EmployeeId] ON [tenant].[ActivityLog] ([EmployeeId]);
GO

CREATE NONCLUSTERED INDEX [IX_ActivityLog_ActorEmployeeId] ON [tenant].[ActivityLog] ([ActorEmployeeId]);
GO

CREATE NONCLUSTERED INDEX [IX_ActivityLog_ActorUserId] ON [tenant].[ActivityLog] ([ActorUserId]);
