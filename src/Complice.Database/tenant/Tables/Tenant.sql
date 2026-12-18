-- A customer business. Every tenant-scoped table points here through TenantId (AD-4).
CREATE TABLE [tenant].[Tenant]
(
    [TenantId]         INT              IDENTITY (1, 1) NOT NULL,
    [PublicId]         UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_Tenant_PublicId] DEFAULT (NEWID()),
    [JurisdictionCode] CHAR(2)          NOT NULL,
    [LegalName]        NVARCHAR(200)    NOT NULL,
    [PreferredCulture] CHAR(2)          NOT NULL CONSTRAINT [DF_Tenant_PreferredCulture] DEFAULT ('en'),
    [CreatedUtc]       DATETIME2(0)     NOT NULL CONSTRAINT [DF_Tenant_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [IsArchived]       BIT              NOT NULL CONSTRAINT [DF_Tenant_IsArchived] DEFAULT (0),
    -- Weekly reminder email to the business's users (ops.Reminder_ListDue). On unless the owner turns it off.
    [RemindersEnabled] BIT              NOT NULL CONSTRAINT [DF_Tenant_RemindersEnabled] DEFAULT (1),
    -- Set when someone hides the first-run checklist on the dashboard (roadmap #16).
    [ChecklistHiddenUtc] DATETIME2(0)   NULL,
    -- The business's logo (roadmap #33): a PNG or JPEG in the business's file folder (AD-8), shown on its policies,
    -- the employees' signing pages and the binder. NULL when there is none.
    [LogoFileKey]      NVARCHAR(200)    NULL,
    [LogoContentType]  VARCHAR(20)      NULL,
    -- "How did you hear about Complice?" at sign-up (roadmap #57): optional, one code of a short fixed list. Business
    -- data, not personal; the admin page counts sign-ups, activation and paid plans by it.
    [HeardFrom]        VARCHAR(20)      NULL,
    -- Automatic reminders to staff 3 and 7 days after a signing link was emailed (roadmap #87, slice G). On unless the
    -- owner turns it off on the business page; tenant.StaffReminder_Send checks it.
    [StaffRemindersEnabled] BIT         NOT NULL CONSTRAINT [DF_Tenant_StaffRemindersEnabled] DEFAULT (1),
    -- Roadmap #116: one of the operator's two ready-made test businesses (one per province). Set only when the business
    -- is created (ops.Admin_ResetTestBusiness, through Tenant_Create), never on an existing one. A test business emails
    -- nobody but its own owner, gets no reminders, is never billed, stays on its trial and is left out of every count.
    [IsTest]           BIT              NOT NULL CONSTRAINT [DF_Tenant_IsTest] DEFAULT (0),
    CONSTRAINT [PK_Tenant] PRIMARY KEY CLUSTERED ([TenantId]),
    CONSTRAINT [CK_Tenant_HeardFrom] CHECK ([HeardFrom] IS NULL OR [HeardFrom] IN
        ('search', 'ai_assistant', 'accountant', 'word_of_mouth', 'social', 'association', 'other')),
    CONSTRAINT [UQ_Tenant_PublicId] UNIQUE ([PublicId]),
    CONSTRAINT [FK_Tenant_Jurisdiction] FOREIGN KEY ([JurisdictionCode]) REFERENCES [rules].[Jurisdiction] ([JurisdictionCode]),
    CONSTRAINT [CK_Tenant_PreferredCulture] CHECK ([PreferredCulture] IN ('en', 'fr')),
    CONSTRAINT [CK_Tenant_Logo] CHECK (([LogoFileKey] IS NULL AND [LogoContentType] IS NULL)
                                    OR ([LogoFileKey] IS NOT NULL AND [LogoContentType] IN ('image/png', 'image/jpeg')))
);
GO

-- Roadmap #116: at most one open test business per province.
CREATE UNIQUE NONCLUSTERED INDEX [UX_Tenant_Test] ON [tenant].[Tenant] ([JurisdictionCode]) WHERE [IsTest] = 1 AND [IsArchived] = 0;
