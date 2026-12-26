-- Proof that an employee completed a training: when, until when it is valid, who gave it, and the
-- certificate file if one was uploaded (FileKey: a relative key in the file store, AD-8).
-- Rows are never deleted. A record entered by mistake is marked removed (RemovedUtc), once, and
-- disappears from lists; the row stays as history.
CREATE TABLE [tenant].[TrainingRecord]
(
    [TrainingRecordId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]         INT            NOT NULL,
    [EmployeeId]       INT            NOT NULL,
    [TrainingCode]     VARCHAR(40)    NOT NULL,
    [CompletedOn]      DATE           NOT NULL,
    [ExpiresOn]        DATE           NULL,
    [Provider]         NVARCHAR(200)  NULL,
    [FileKey]          NVARCHAR(400)  NULL,
    [FileName]         NVARCHAR(200)  NULL,
    [ContentType]      VARCHAR(100)   NULL,
    [RecordedUtc]      DATETIME2(0)   NOT NULL CONSTRAINT [DF_TrainingRecord_RecordedUtc] DEFAULT (SYSUTCDATETIME()),
    [RecordedByUserId] INT            NOT NULL,
    [RemovedUtc]       DATETIME2(0)   NULL,
    [RemovedByUserId]  INT            NULL,
    -- Roadmap #39: the completion behind this record when the person took the business's own training through their
    -- link (TrainingCode 'own-{OwnTrainingId}'); RecordedByUserId is then the person who sent it. NULL when the owner
    -- recorded it.
    [TrainingCompletionId] INT        NULL,
    CONSTRAINT [PK_TrainingRecord] PRIMARY KEY CLUSTERED ([TrainingRecordId]),
    CONSTRAINT [FK_TrainingRecord_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_TrainingRecord_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_TrainingRecord_RecordedBy] FOREIGN KEY ([RecordedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_TrainingRecord_RemovedBy] FOREIGN KEY ([RemovedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_TrainingRecord_Completion] FOREIGN KEY ([TrainingCompletionId]) REFERENCES [tenant].[TrainingCompletion] ([TrainingCompletionId]),
    CONSTRAINT [CK_TrainingRecord_ExpiresOn] CHECK ([ExpiresOn] IS NULL OR [ExpiresOn] > [CompletedOn]),
    CONSTRAINT [CK_TrainingRecord_File] CHECK (([FileKey] IS NULL AND [FileName] IS NULL AND [ContentType] IS NULL)
                                            OR ([FileKey] IS NOT NULL AND [FileName] IS NOT NULL AND [ContentType] IS NOT NULL))
);
GO

CREATE NONCLUSTERED INDEX [IX_TrainingRecord_Tenant] ON [tenant].[TrainingRecord] ([TenantId], [TrainingCode], [EmployeeId]);
GO

-- Deleting a row checks the foreign keys that point to it: without an index on the pointing column the check scans the
-- whole table and waits on other businesses' locked rows, which made parallel deletes deadlock (quality loop round 1).
CREATE NONCLUSTERED INDEX [IX_TrainingRecord_Employee] ON [tenant].[TrainingRecord] ([EmployeeId]);

GO

CREATE NONCLUSTERED INDEX [IX_TrainingRecord_Completion] ON [tenant].[TrainingRecord] ([TrainingCompletionId]) WHERE [TrainingCompletionId] IS NOT NULL;
