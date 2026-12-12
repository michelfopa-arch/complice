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
    CONSTRAINT [PK_Tenant] PRIMARY KEY CLUSTERED ([TenantId]),
    CONSTRAINT [UQ_Tenant_PublicId] UNIQUE ([PublicId]),
    CONSTRAINT [FK_Tenant_Jurisdiction] FOREIGN KEY ([JurisdictionCode]) REFERENCES [rules].[Jurisdiction] ([JurisdictionCode]),
    CONSTRAINT [CK_Tenant_PreferredCulture] CHECK ([PreferredCulture] IN ('en', 'fr'))
);
