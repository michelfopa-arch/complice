-- One party initialled one page of a contract (roadmap #102), as on paper. Insert-only: never updated or deleted
-- (except by the purge). Party 'employee' (through their link: EmployeeId, ContractTokenId) or 'employer' (the
-- countersignature: UserId). Method 'drawn' (MarkFileKey: the PNG drawn, MarkHash its SHA-256) or 'typed'
-- (InitialsText; MarkHash the SHA-256 of that text in UTF-8). One row per party and page.
CREATE TABLE [tenant].[ContractInitial]
(
    [ContractInitialId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]          INT            NOT NULL,
    [ContractSignerId]  INT            NOT NULL,
    [Party]             VARCHAR(8)     NOT NULL,
    [EmployeeId]        INT            NULL,
    [UserId]            INT            NULL,
    [PageNumber]        INT            NOT NULL,
    [InitialledUtc]     DATETIME2(0)   NOT NULL CONSTRAINT [DF_ContractInitial_InitialledUtc] DEFAULT (SYSUTCDATETIME()),
    [Method]            VARCHAR(5)     NOT NULL,
    [InitialsText]      NVARCHAR(12)   NULL,
    [MarkFileKey]       NVARCHAR(400)  NULL,
    [MarkHash]          BINARY(32)     NOT NULL,
    [ContractTokenId]   INT            NULL,
    CONSTRAINT [PK_ContractInitial] PRIMARY KEY CLUSTERED ([ContractInitialId]),
    CONSTRAINT [UQ_ContractInitial] UNIQUE ([ContractSignerId], [Party], [PageNumber]),
    CONSTRAINT [FK_ContractInitial_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_ContractInitial_Signer] FOREIGN KEY ([ContractSignerId]) REFERENCES [tenant].[ContractSigner] ([ContractSignerId]),
    CONSTRAINT [FK_ContractInitial_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_ContractInitial_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_ContractInitial_Token] FOREIGN KEY ([ContractTokenId]) REFERENCES [auth].[ContractToken] ([ContractTokenId]),
    CONSTRAINT [CK_ContractInitial_Party] CHECK (([Party] = 'employee' AND [EmployeeId] IS NOT NULL AND [UserId] IS NULL)
                                              OR ([Party] = 'employer' AND [UserId] IS NOT NULL AND [EmployeeId] IS NULL)),
    CONSTRAINT [CK_ContractInitial_Method] CHECK (([Method] = 'drawn' AND [MarkFileKey] IS NOT NULL)
                                               OR ([Method] = 'typed' AND [InitialsText] IS NOT NULL)),
    CONSTRAINT [CK_ContractInitial_Page] CHECK ([PageNumber] BETWEEN 1 AND 50)
);
GO

-- Foreign key lookups (deleting a person, a user, a link or a business) seek instead of scanning the table.
CREATE NONCLUSTERED INDEX [IX_ContractInitial_Tenant] ON [tenant].[ContractInitial] ([TenantId]);
GO

CREATE NONCLUSTERED INDEX [IX_ContractInitial_Employee] ON [tenant].[ContractInitial] ([EmployeeId]) WHERE [EmployeeId] IS NOT NULL;
GO

CREATE NONCLUSTERED INDEX [IX_ContractInitial_User] ON [tenant].[ContractInitial] ([UserId]) WHERE [UserId] IS NOT NULL;
GO

CREATE NONCLUSTERED INDEX [IX_ContractInitial_Token] ON [tenant].[ContractInitial] ([ContractTokenId]) WHERE [ContractTokenId] IS NOT NULL;
