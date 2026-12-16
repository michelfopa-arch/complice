-- The reminder 14 days before a subcontractor document expires (roadmap #101): one row per document that has an expiry
-- date, kept in step by tenant.ContractorReminder_Sync. IsCurrent: the document is the latest of its kind for a
-- subcontractor still listed (an earlier clearance replaced by a newer one is not reminded). SentUtc: when the
-- reminder was recorded (emails queued, or none because reminders are off); never twice. ExpiredSentUtc: the same for
-- the final notice on the day the document expires (Director, 2026-12-16), recorded separately; set when the row is
-- made for a document already expired, so a document entered after its end date gets no notice.
-- Not under Row-Level Security and no foreign key, like ops.PolicyUpdateEmail: the reminder worker lists the businesses
-- due without a business in the session. It holds ids and dates only, no names.
CREATE TABLE [ops].[ContractorReminder]
(
    [ContractorDocumentId] INT          NOT NULL,
    [TenantId]                INT          NOT NULL,
    [ExpiresOn]               DATE         NOT NULL,
    [IsCurrent]               BIT          NOT NULL,
    [SentUtc]                 DATETIME2(0) NULL,
    [EmailsQueued]            INT          NULL,
    [ExpiredSentUtc]          DATETIME2(0) NULL,
    [ExpiredEmailsQueued]     INT          NULL,
    CONSTRAINT [PK_ContractorReminder] PRIMARY KEY CLUSTERED ([ContractorDocumentId])
);
GO

CREATE NONCLUSTERED INDEX [IX_ContractorReminder_Due] ON [ops].[ContractorReminder] ([ExpiresOn]) INCLUDE ([TenantId], [IsCurrent], [SentUtc], [ExpiredSentUtc]);
GO

CREATE NONCLUSTERED INDEX [IX_ContractorReminder_Tenant] ON [ops].[ContractorReminder] ([TenantId]);
