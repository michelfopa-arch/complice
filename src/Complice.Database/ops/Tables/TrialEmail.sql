-- The trial emails sent to a business (roadmap #50): one row per email, so each goes once.
--   welcome  the first days: the first steps;
--   day7     halfway: what is left to do;
--   ending   2 days before the 14-day trial ends: what the free plan keeps, and the plans.
-- Not under Row-Level Security and no foreign key, like ops.ReminderLog: bookkeeping that holds no business data.
CREATE TABLE [ops].[TrialEmail]
(
    [TenantId]     INT          NOT NULL,
    [EmailCode]    VARCHAR(10)  NOT NULL,
    [SentUtc]      DATETIME2(0) NOT NULL CONSTRAINT [DF_TrialEmail_SentUtc] DEFAULT (SYSUTCDATETIME()),
    [EmailsQueued] INT          NOT NULL,
    CONSTRAINT [PK_TrialEmail] PRIMARY KEY CLUSTERED ([TenantId], [EmailCode]),
    CONSTRAINT [CK_TrialEmail_Code] CHECK ([EmailCode] IN ('welcome', 'day7', 'ending'))
);
