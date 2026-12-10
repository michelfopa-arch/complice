-- Each time the reminder service looked at a business, and how many emails it queued (0 = nothing to say,
-- or reminders turned off). Keeps reminders to one check a day and one email a week per business.
-- Not under Row-Level Security: the background service reads it across businesses, and it holds no business data.
-- No foreign key to tenant.Tenant on purpose: bookkeeping must never block removing a business.
CREATE TABLE [ops].[ReminderLog]
(
    [ReminderLogId] INT          IDENTITY (1, 1) NOT NULL,
    [TenantId]      INT          NOT NULL,
    [CheckedUtc]    DATETIME2(0) NOT NULL CONSTRAINT [DF_ReminderLog_CheckedUtc] DEFAULT (SYSUTCDATETIME()),
    [EmailsQueued]  INT          NOT NULL,
    [IsTest]        BIT          NOT NULL CONSTRAINT [DF_ReminderLog_IsTest] DEFAULT (0),
    CONSTRAINT [PK_ReminderLog] PRIMARY KEY CLUSTERED ([ReminderLogId])
);
GO

CREATE NONCLUSTERED INDEX [IX_ReminderLog_TenantId_CheckedUtc]
    ON [ops].[ReminderLog] ([TenantId], [CheckedUtc]) INCLUDE ([EmailsQueued], [IsTest]);
