-- What was done for a new employee, and when. Insert-only (AD-7): the latest row per step counts.
-- StepCode: 'pack_sent' (the new-hire pack was emailed), 'esa_poster' (Ontario: the owner recorded the
-- employment standards poster as given; before NH-04 it was also recorded when the pack was emailed),
-- 'esa_poster_link' (Ontario: the pack email carried the link to the poster; the owner still confirms it was given), 'job_info' (Ontario: they were given the written job information),
-- 'safety_info' (Québec: they were told about the risks of their work and how to work safely).
CREATE TABLE [tenant].[NewHireStep]
(
    [NewHireStepId]    INT           IDENTITY (1, 1) NOT NULL,
    [TenantId]         INT           NOT NULL,
    [EmployeeId]       INT           NOT NULL,
    [StepCode]         VARCHAR(20)   NOT NULL,
    [DoneOn]           DATE          NOT NULL,
    [RecordedUtc]      DATETIME2(0)  NOT NULL CONSTRAINT [DF_NewHireStep_RecordedUtc] DEFAULT (SYSUTCDATETIME()),
    [RecordedByUserId] INT           NOT NULL,
    CONSTRAINT [PK_NewHireStep] PRIMARY KEY CLUSTERED ([NewHireStepId]),
    CONSTRAINT [FK_NewHireStep_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_NewHireStep_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_NewHireStep_RecordedBy] FOREIGN KEY ([RecordedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_NewHireStep_Code] CHECK ([StepCode] IN ('pack_sent', 'esa_poster', 'esa_poster_link', 'job_info', 'safety_info'))
);
GO

CREATE NONCLUSTERED INDEX [IX_NewHireStep_Employee] ON [tenant].[NewHireStep] ([TenantId], [EmployeeId], [StepCode]);
