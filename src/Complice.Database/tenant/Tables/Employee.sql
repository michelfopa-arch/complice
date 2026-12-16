-- A person who works for the business and signs its policies. No account: they sign through emailed links.
-- StartedOn: their first day, which starts the new-hire deadlines (NULL for employees added before it was asked).
-- AddedAsNewHire: what the owner answered when adding the person by hand (roadmap #87): 1 a new hire, 0 already
-- working here (never a new hire, whatever StartedOn says: it may be approximate). NULL: not asked (imported, or
-- added before the question); the dates decide (NewHireData.IsNewHire).
-- NewLinkAskedUtc (roadmap #87, slice G): when the person last asked for a new signing link from an expired one while
-- having no email address on file, so the owners were told instead; at most one such note a day (SigningLink_Renew).
CREATE TABLE [tenant].[Employee]
(
    [EmployeeId]       INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]         INT            NOT NULL,
    [PublicId]         UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_Employee_PublicId] DEFAULT (NEWID()),
    [FullName]         NVARCHAR(200)  NOT NULL,
    [Email]            NVARCHAR(256)  NULL,
    [JobTitle]         NVARCHAR(100)  NULL,
    [PreferredCulture] CHAR(2)        NOT NULL CONSTRAINT [DF_Employee_PreferredCulture] DEFAULT ('en'),
    [IsArchived]       BIT            NOT NULL CONSTRAINT [DF_Employee_IsArchived] DEFAULT (0),
    [CreatedUtc]       DATETIME2(0)   NOT NULL CONSTRAINT [DF_Employee_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [StartedOn]        DATE           NULL,
    [AddedAsNewHire]   BIT            NULL,
    [NewLinkAskedUtc]  DATETIME2(0)   NULL,
    CONSTRAINT [PK_Employee] PRIMARY KEY CLUSTERED ([EmployeeId]),
    CONSTRAINT [UQ_Employee_PublicId] UNIQUE ([PublicId]),
    CONSTRAINT [FK_Employee_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [CK_Employee_PreferredCulture] CHECK ([PreferredCulture] IN ('en', 'fr'))
);
GO

-- Two employees of one business cannot share an email address.
CREATE UNIQUE NONCLUSTERED INDEX [UX_Employee_TenantEmail] ON [tenant].[Employee] ([TenantId], [Email]) WHERE [Email] IS NOT NULL;
GO

-- tenant.Tenant_Purge deletes a closed business's rows by TenantId, and deleting the business checks this column: without
-- this index both scanned (and locked) every business's rows, which made parallel purges deadlock (quality loop round 1).
CREATE NONCLUSTERED INDEX [IX_Employee_Tenant] ON [tenant].[Employee] ([TenantId]);
