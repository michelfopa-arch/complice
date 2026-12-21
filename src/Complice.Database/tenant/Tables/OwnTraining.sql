-- A training the owner imported (roadmap #39, docs/design/imported-training-2026-12-16.md): a PDF or a video link the
-- business chose. Complice writes no course and does not review this content. Stable identity only: the content lives
-- in tenant.OwnTrainingVersion, insert-only. The app calls it "own-{OwnTrainingId}" (tenant.TrainingRecord.TrainingCode).
-- ValidMonths: how long a completion stays valid (NULL: it does not expire); a setting, updated in place (records
-- already made keep their expiry). RemovedUtc: taken out of the list; assignments are withdrawn, but versions, files
-- and completions stay as proof until the business's data is deleted.
CREATE TABLE [tenant].[OwnTraining]
(
    [OwnTrainingId]   INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]        INT            NOT NULL,
    [ValidMonths]     INT            NULL,
    [CreatedUtc]      DATETIME2(0)   NOT NULL CONSTRAINT [DF_OwnTraining_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId] INT            NOT NULL,
    [RemovedUtc]      DATETIME2(0)   NULL,
    [RemovedByUserId] INT            NULL,
    CONSTRAINT [PK_OwnTraining] PRIMARY KEY CLUSTERED ([OwnTrainingId]),
    CONSTRAINT [FK_OwnTraining_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_OwnTraining_CreatedBy] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_OwnTraining_RemovedBy] FOREIGN KEY ([RemovedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_OwnTraining_ValidMonths] CHECK ([ValidMonths] IS NULL OR [ValidMonths] BETWEEN 1 AND 120)
);
GO

CREATE NONCLUSTERED INDEX [IX_OwnTraining_Tenant] ON [tenant].[OwnTraining] ([TenantId], [OwnTrainingId]);
