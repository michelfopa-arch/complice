-- Who must take an imported training (roadmap #39): one row when the owner sends it to a person. Pending while it is
-- not withdrawn and the person has no completion of this training made after AssignedUtc (tenant.fn_PendingTrainings).
-- Not proof (tenant.TrainingCompletion is): OpenedVersionId and OpenedUtc record the first open of the latest version
-- through the person's link (the file, the play button or the outside link), and FirstTryRight the questions right on
-- the first try of that version's quiz; both are copied into the completion. Opening a newer version starts again.
-- WithdrawnUtc: the training was removed.
CREATE TABLE [tenant].[TrainingAssignment]
(
    [TrainingAssignmentId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]             INT            NOT NULL,
    [OwnTrainingId]        INT            NOT NULL,
    [EmployeeId]           INT            NOT NULL,
    [AssignedUtc]          DATETIME2(0)   NOT NULL CONSTRAINT [DF_TrainingAssignment_AssignedUtc] DEFAULT (SYSUTCDATETIME()),
    [AssignedByUserId]     INT            NOT NULL,
    [WithdrawnUtc]         DATETIME2(0)   NULL,
    [OpenedVersionId]      INT            NULL,
    [OpenedUtc]            DATETIME2(0)   NULL,
    [FirstTryRight]        TINYINT        NULL,
    CONSTRAINT [PK_TrainingAssignment] PRIMARY KEY CLUSTERED ([TrainingAssignmentId]),
    CONSTRAINT [FK_TrainingAssignment_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_TrainingAssignment_OwnTraining] FOREIGN KEY ([OwnTrainingId]) REFERENCES [tenant].[OwnTraining] ([OwnTrainingId]),
    CONSTRAINT [FK_TrainingAssignment_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_TrainingAssignment_AssignedBy] FOREIGN KEY ([AssignedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_TrainingAssignment_OpenedVersion] FOREIGN KEY ([OpenedVersionId]) REFERENCES [tenant].[OwnTrainingVersion] ([OwnTrainingVersionId]),
    CONSTRAINT [CK_TrainingAssignment_Opened] CHECK (([OpenedVersionId] IS NULL AND [OpenedUtc] IS NULL) OR ([OpenedVersionId] IS NOT NULL AND [OpenedUtc] IS NOT NULL))
);
GO

-- One active assignment per person and training.
CREATE UNIQUE NONCLUSTERED INDEX [UX_TrainingAssignment_Active] ON [tenant].[TrainingAssignment] ([TenantId], [OwnTrainingId], [EmployeeId])
    WHERE [WithdrawnUtc] IS NULL;
GO

-- For the foreign keys (deletes check them by these columns).
CREATE NONCLUSTERED INDEX [IX_TrainingAssignment_Employee] ON [tenant].[TrainingAssignment] ([EmployeeId]);
GO

CREATE NONCLUSTERED INDEX [IX_TrainingAssignment_OwnTraining] ON [tenant].[TrainingAssignment] ([OwnTrainingId]);
GO

CREATE NONCLUSTERED INDEX [IX_TrainingAssignment_OpenedVersion] ON [tenant].[TrainingAssignment] ([OpenedVersionId]) WHERE [OpenedVersionId] IS NOT NULL;
GO

-- For tenant.Tenant_Purge (a delete by TenantId) and the pending list of one business.
CREATE NONCLUSTERED INDEX [IX_TrainingAssignment_Tenant] ON [tenant].[TrainingAssignment] ([TenantId], [EmployeeId]);
