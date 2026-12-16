-- What was done for a new employee, and when. Insert-only (AD-7): the latest row per step counts.
-- StepCode: 'pack_sent' (the new-hire pack was emailed), 'esa_poster' (Ontario: the owner recorded the employment
-- standards poster as given, and how: Method; before NH-04 it was also recorded when the pack was emailed, Method
-- NULL), 'esa_poster_link' (Ontario: the pack email linked to the poster PDF; never "given" by itself, NH-04),
-- 'esa_poster_open' (Ontario: the person opened the poster through Complice's link, the first time only; no user,
-- RecordedByUserId NULL), 'job_info' (Ontario: they were given the written job information), 'safety_info' (Québec:
-- they were told about the risks of their work and how to work safely), 'rights_open' (Québec, roadmap #103: the
-- person opened the CNESST rights page through Complice's link, the first time only; no user), 'pack_done' (roadmap
-- #103: every step of the new-hire pack was done; recorded once, no user, and the owners were emailed).
-- Method ('esa_poster' only): 'printed' (a printed copy), 'email' (by email) or 'link' (a link to the poster).
CREATE TABLE [tenant].[NewHireStep]
(
    [NewHireStepId]    INT           IDENTITY (1, 1) NOT NULL,
    [TenantId]         INT           NOT NULL,
    [EmployeeId]       INT           NOT NULL,
    [StepCode]         VARCHAR(20)   NOT NULL,
    [DoneOn]           DATE          NOT NULL,
    [RecordedUtc]      DATETIME2(0)  NOT NULL CONSTRAINT [DF_NewHireStep_RecordedUtc] DEFAULT (SYSUTCDATETIME()),
    [RecordedByUserId] INT           NULL,
    [Method]           VARCHAR(10)   NULL,
    CONSTRAINT [PK_NewHireStep] PRIMARY KEY CLUSTERED ([NewHireStepId]),
    CONSTRAINT [FK_NewHireStep_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_NewHireStep_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_NewHireStep_RecordedBy] FOREIGN KEY ([RecordedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_NewHireStep_Code] CHECK ([StepCode] IN ('pack_sent', 'esa_poster', 'esa_poster_link', 'esa_poster_open', 'job_info', 'safety_info', 'rights_open', 'pack_done')),
    CONSTRAINT [CK_NewHireStep_Method] CHECK ([Method] IS NULL OR [Method] IN ('printed', 'email', 'link')),
    CONSTRAINT [CK_NewHireStep_RecordedBy] CHECK ([RecordedByUserId] IS NOT NULL OR [StepCode] IN ('esa_poster_open', 'rights_open', 'pack_done'))
);
GO

CREATE NONCLUSTERED INDEX [IX_NewHireStep_Employee] ON [tenant].[NewHireStep] ([TenantId], [EmployeeId], [StepCode]);
GO

-- Deleting a row checks the foreign keys that point to it: without an index on the pointing column the check scans the
-- whole table and waits on other businesses' locked rows, which made parallel deletes deadlock (quality loop round 1).
CREATE NONCLUSTERED INDEX [IX_NewHireStep_EmployeeId] ON [tenant].[NewHireStep] ([EmployeeId]);
