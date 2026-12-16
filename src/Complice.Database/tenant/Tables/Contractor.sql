-- A business the owner hires for a contract (roadmap #101), to keep its official documents (the CNESST
-- attestation in Québec, the WSIB clearance in Ontario) in tenant.ContractorDocument.
-- AccountNumber: the NEQ (Québec) or the WSIB account number (Ontario), as the owner typed it; optional.
-- Rows are never deleted while the business lives: a subcontractor removed by the owner keeps its row (RemovedUtc)
-- and its documents as history, and disappears from lists, the dashboard, reminders and the binder.
CREATE TABLE [tenant].[Contractor]
(
    [ContractorId]  INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]         INT            NOT NULL,
    [Name]             NVARCHAR(200)  NOT NULL,
    [ContactEmail]     NVARCHAR(256)  NULL,
    [AccountNumber]    NVARCHAR(40)   NULL,
    [CreatedUtc]       DATETIME2(0)   NOT NULL CONSTRAINT [DF_Contractor_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId]  INT            NOT NULL,
    [RemovedUtc]       DATETIME2(0)   NULL,
    [RemovedByUserId]  INT            NULL,
    CONSTRAINT [PK_Contractor] PRIMARY KEY CLUSTERED ([ContractorId]),
    CONSTRAINT [FK_Contractor_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_Contractor_CreatedBy] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_Contractor_RemovedBy] FOREIGN KEY ([RemovedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_Contractor_Name] CHECK (LEN([Name]) > 0)
);
GO

CREATE NONCLUSTERED INDEX [IX_Contractor_Tenant] ON [tenant].[Contractor] ([TenantId], [ContractorId]);
