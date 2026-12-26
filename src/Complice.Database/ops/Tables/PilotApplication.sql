-- Applications to the free 4-week pilot programme (roadmap #58), sent from the pilot page of each province's site.
-- Pilots apply themselves (inbound only). Read by the operator on the admin page; not under Row-Level Security.
-- ConsentText keeps the exact words the person agreed to (to be contacted about this pilot only, CASL).
-- Deleted after 1 year by ops.Retention_Purge.
CREATE TABLE [ops].[PilotApplication]
(
    [PilotApplicationId] INT            IDENTITY (1, 1) NOT NULL,
    [JurisdictionCode]   CHAR(2)        NOT NULL,
    [Culture]            CHAR(2)        NOT NULL,
    [BusinessName]       NVARCHAR(200)  NOT NULL,
    [ContactName]        NVARCHAR(100)  NOT NULL,
    [Email]              NVARCHAR(256)  NOT NULL,
    -- Number of employees, as a band: n1_4, n5_19, n20_49, n50_plus (the pilot is for 5 to 49).
    [EmployeeBand]       VARCHAR(10)    NOT NULL,
    -- The same codes as the set-up question "sector".
    [Sector]             VARCHAR(20)    NOT NULL,
    -- "What do you hope Complice will help you fix?"
    [Hope]               NVARCHAR(2000) NOT NULL,
    [ConsentText]        NVARCHAR(500)  NOT NULL,
    -- Where the applicant came from: the label on the link they followed (for example /fr/pilot?src=gads-jan), so
    -- each paid or free channel is judged by the applications it brings. A campaign name, never about the person;
    -- no cookie. NULL when the link had none. Lower-case letters, digits and hyphens only (PilotData.CleanSource).
    [Source]             VARCHAR(40)    NULL,
    [CreatedUtc]         DATETIME2(0)   NOT NULL CONSTRAINT [DF_PilotApplication_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PilotApplication] PRIMARY KEY CLUSTERED ([PilotApplicationId]),
    CONSTRAINT [FK_PilotApplication_Jurisdiction] FOREIGN KEY ([JurisdictionCode]) REFERENCES [rules].[Jurisdiction] ([JurisdictionCode]),
    CONSTRAINT [CK_PilotApplication_Culture] CHECK ([Culture] IN ('en', 'fr')),
    CONSTRAINT [CK_PilotApplication_EmployeeBand] CHECK ([EmployeeBand] IN ('n1_4', 'n5_19', 'n20_49', 'n50_plus')),
    CONSTRAINT [CK_PilotApplication_Source] CHECK ([Source] IS NULL OR ([Source] <> '' AND [Source] NOT LIKE '%[^a-z0-9-]%' COLLATE Latin1_General_BIN2)),
    CONSTRAINT [CK_PilotApplication_Sector] CHECK ([Sector] IN ('food', 'retail', 'health', 'construction', 'industrial', 'office', 'other'))
);
GO

CREATE INDEX [IX_PilotApplication_Email] ON [ops].[PilotApplication] ([Email], [CreatedUtc]);
GO

CREATE INDEX [IX_PilotApplication_CreatedUtc] ON [ops].[PilotApplication] ([CreatedUtc]);
