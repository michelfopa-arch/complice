-- A contract the business uploaded as a PDF to have staff sign it (roadmap #102, phase 1). The business's own
-- document: Complice never reads, reviews or comments on its content. The original file is kept exactly as uploaded
-- (FileKey, a relative key in the file store, AD-8) with its SHA-256 (FileHash): every signature records that
-- fingerprint, and the signed copy is built from a copy of it (initials stamped, a signature page appended).
-- Each person who must sign has a tenant.ContractSigner row (their own copy, countersigned by the employer).
-- ArchivedUtc: taken out of the list; open links stop working; rows stay as history. Never deleted except by the purge.
CREATE TABLE [tenant].[Contract]
(
    [ContractId]       INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]         INT            NOT NULL,
    [Title]            NVARCHAR(200)  NOT NULL,
    [Description]      NVARCHAR(1000) NULL,
    [FileKey]          NVARCHAR(400)  NOT NULL,
    [FileName]         NVARCHAR(200)  NOT NULL,
    [FileSize]         INT            NOT NULL,
    [PageCount]        INT            NOT NULL,
    [FileHash]         BINARY(32)     NOT NULL,
    [CreatedUtc]       DATETIME2(0)   NOT NULL CONSTRAINT [DF_Contract_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId]  INT            NOT NULL,
    [ArchivedUtc]      DATETIME2(0)   NULL,
    [ArchivedByUserId] INT            NULL,
    CONSTRAINT [PK_Contract] PRIMARY KEY CLUSTERED ([ContractId]),
    CONSTRAINT [FK_Contract_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_Contract_CreatedBy] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_Contract_ArchivedBy] FOREIGN KEY ([ArchivedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_Contract_Pages] CHECK ([PageCount] BETWEEN 1 AND 50),
    CONSTRAINT [CK_Contract_Size] CHECK ([FileSize] BETWEEN 1 AND 10485760)
);
GO

CREATE NONCLUSTERED INDEX [IX_Contract_Tenant] ON [tenant].[Contract] ([TenantId], [ContractId]);
GO

-- Foreign key lookups (deleting a user or a business) seek instead of scanning the table.
CREATE NONCLUSTERED INDEX [IX_Contract_CreatedBy] ON [tenant].[Contract] ([CreatedByUserId]);
GO

CREATE NONCLUSTERED INDEX [IX_Contract_ArchivedBy] ON [tenant].[Contract] ([ArchivedByUserId]) WHERE [ArchivedByUserId] IS NOT NULL;
