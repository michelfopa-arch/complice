-- One person who must sign a contract (roadmap #102): their own copy of it. The person signs first (initials on every
-- page, then the signature), then the employer countersigns the same way. When the last party signs, the signed copy
-- is built and kept once: SignedFileKey (file store) and SignedFileHash (SHA-256 of that PDF), with CompletedUtc.
-- The proof itself is in tenant.ContractInitial and tenant.ContractSignature (insert-only).
CREATE TABLE [tenant].[ContractSigner]
(
    [ContractSignerId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]         INT            NOT NULL,
    [ContractId]       INT            NOT NULL,
    [EmployeeId]       INT            NOT NULL,
    [AddedUtc]         DATETIME2(0)   NOT NULL CONSTRAINT [DF_ContractSigner_AddedUtc] DEFAULT (SYSUTCDATETIME()),
    [AddedByUserId]    INT            NOT NULL,
    [SignedFileKey]    NVARCHAR(400)  NULL,
    [SignedFileHash]   BINARY(32)     NULL,
    [CompletedUtc]     DATETIME2(0)   NULL,
    CONSTRAINT [PK_ContractSigner] PRIMARY KEY CLUSTERED ([ContractSignerId]),
    CONSTRAINT [UQ_ContractSigner] UNIQUE ([ContractId], [EmployeeId]),
    CONSTRAINT [FK_ContractSigner_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_ContractSigner_Contract] FOREIGN KEY ([ContractId]) REFERENCES [tenant].[Contract] ([ContractId]),
    CONSTRAINT [FK_ContractSigner_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_ContractSigner_AddedBy] FOREIGN KEY ([AddedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_ContractSigner_Completed] CHECK (([SignedFileKey] IS NULL AND [SignedFileHash] IS NULL AND [CompletedUtc] IS NULL)
                                                 OR ([SignedFileKey] IS NOT NULL AND [SignedFileHash] IS NOT NULL AND [CompletedUtc] IS NOT NULL))
);
GO

CREATE NONCLUSTERED INDEX [IX_ContractSigner_Employee] ON [tenant].[ContractSigner] ([TenantId], [EmployeeId]);
GO

-- Foreign key lookups (deleting a person, a user or a contract) seek instead of scanning the table.
CREATE NONCLUSTERED INDEX [IX_ContractSigner_EmployeeId] ON [tenant].[ContractSigner] ([EmployeeId]);
GO

CREATE NONCLUSTERED INDEX [IX_ContractSigner_AddedBy] ON [tenant].[ContractSigner] ([AddedByUserId]);
GO

CREATE NONCLUSTERED INDEX [IX_ContractSigner_Tenant] ON [tenant].[ContractSigner] ([TenantId], [ContractId]);
