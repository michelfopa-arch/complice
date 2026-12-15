-- The end of each business's journal chain (roadmap #93, slice 4): the number and fingerprint of its latest
-- tenant.ActivityLog entry. tenant.Activity_Record locks this row (UPDLOCK) to number the next entry, so entries of
-- one business are written one at a time, with consecutive numbers.
-- Not under Row-Level Security and no foreign key, like ops.TrialExtension: it holds only ids and hashes, no personal
-- data, and the nightly sealed copy (slice 6) reads every business without a tenant session. Created by
-- tenant.Tenant_Create (or by the first entry); deleted with the business (tenant.Tenant_Purge).
-- LastSeq 0 and LastHash of 32 zero bytes: an empty journal (the genesis value of the first entry's PrevHash).
CREATE TABLE [ops].[ProofChainHead]
(
    [TenantId]   INT          NOT NULL,
    [LastSeq]    INT          NOT NULL,
    [LastHash]   BINARY(32)   NOT NULL,
    [UpdatedUtc] DATETIME2(0) NOT NULL CONSTRAINT [DF_ProofChainHead_UpdatedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ProofChainHead] PRIMARY KEY CLUSTERED ([TenantId]),
    CONSTRAINT [CK_ProofChainHead_LastSeq] CHECK ([LastSeq] >= 0)
);
