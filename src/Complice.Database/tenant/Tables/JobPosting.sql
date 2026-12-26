-- A job posting written with the Ontario job posting builder (roadmap #121), saved so the business can reuse it.
-- What the owner typed, not a finished document: the page builds the text and the checklist from it each time.
-- Ontario businesses only (the rules are Ontario's: Employment Standards Act, 2000, Part III.1; O. Reg. 476/24).
-- PayPeriod: 'hour', 'month' or 'year'. PayMin alone is a fixed pay. HoursPerWeek: hourly pay only.
CREATE TABLE [tenant].[JobPosting]
(
    [JobPostingId]    INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]        INT            NOT NULL,
    [Title]           NVARCHAR(150)  NOT NULL,
    [Duties]          NVARCHAR(4000) NOT NULL,
    [Qualifications]  NVARCHAR(2000) NULL,
    [PayMin]          DECIMAL(12, 2) NULL,
    [PayMax]          DECIMAL(12, 2) NULL,
    [PayPeriod]       VARCHAR(5)     NOT NULL CONSTRAINT [DF_JobPosting_PayPeriod] DEFAULT ('hour'),
    [HoursPerWeek]    DECIMAL(5, 2)  NULL,
    [ExistingVacancy] BIT            NULL,
    [UsesAi]          BIT            NULL,
    [EmployeeCount]   INT            NULL,
    [CreatedByUserId] INT            NOT NULL,
    [CreatedUtc]      DATETIME2(0)   NOT NULL CONSTRAINT [DF_JobPosting_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedUtc]      DATETIME2(0)   NOT NULL CONSTRAINT [DF_JobPosting_UpdatedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_JobPosting] PRIMARY KEY CLUSTERED ([JobPostingId]),
    CONSTRAINT [FK_JobPosting_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_JobPosting_CreatedBy] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_JobPosting_Period] CHECK ([PayPeriod] IN ('hour', 'month', 'year')),
    CONSTRAINT [CK_JobPosting_Pay] CHECK (([PayMin] IS NULL OR [PayMin] > 0) AND ([PayMax] IS NULL OR [PayMax] > 0)
        AND ([PayMin] IS NULL OR [PayMax] IS NULL OR [PayMax] >= [PayMin])),
    CONSTRAINT [CK_JobPosting_Hours] CHECK ([HoursPerWeek] IS NULL OR ([HoursPerWeek] > 0 AND [HoursPerWeek] <= 80)),
    CONSTRAINT [CK_JobPosting_Employees] CHECK ([EmployeeCount] IS NULL OR [EmployeeCount] >= 0)
);
GO
CREATE NONCLUSTERED INDEX [IX_JobPosting_Tenant] ON [tenant].[JobPosting] ([TenantId], [UpdatedUtc]);
