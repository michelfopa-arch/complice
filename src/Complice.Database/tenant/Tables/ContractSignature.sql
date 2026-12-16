-- One party signed their copy of a contract (roadmap #102), after initialling every page. Insert-only, like
-- tenant.Acknowledgment: never updated or deleted (except by the purge). DocumentHash: the SHA-256 of the original
-- PDF the party saw (tenant.Contract.FileHash). TypedName: the name the party typed in an empty box (NameEntry
-- 'typed', the policy rule NH-05). Method 'drawn' (MarkFileKey: the PNG drawn, MarkHash its SHA-256) or 'typed'.
-- Party 'employee' (through their link: EmployeeId, ContractTokenId, IP address and browser) or 'employer' (the
-- countersignature by a signed-in user: UserId).
CREATE TABLE [tenant].[ContractSignature]
(
    [ContractSignatureId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]            INT            NOT NULL,
    [ContractSignerId]    INT            NOT NULL,
    [Party]               VARCHAR(8)     NOT NULL,
    [EmployeeId]          INT            NULL,
    [UserId]              INT            NULL,
    [SignedUtc]           DATETIME2(0)   NOT NULL CONSTRAINT [DF_ContractSignature_SignedUtc] DEFAULT (SYSUTCDATETIME()),
    [TypedName]           NVARCHAR(200)  NOT NULL,
    [NameEntry]           VARCHAR(5)     NOT NULL,
    [Culture]             CHAR(2)        NOT NULL,
    [DocumentHash]        BINARY(32)     NOT NULL,
    [Method]              VARCHAR(5)     NOT NULL,
    [MarkFileKey]         NVARCHAR(400)  NULL,
    [MarkHash]            BINARY(32)     NULL,
    [IpAddress]           VARCHAR(45)    NULL,
    [UserAgent]           NVARCHAR(500)  NULL,
    [ContractTokenId]     INT            NULL,
    CONSTRAINT [PK_ContractSignature] PRIMARY KEY CLUSTERED ([ContractSignatureId]),
    CONSTRAINT [UQ_ContractSignature] UNIQUE ([ContractSignerId], [Party]),
    CONSTRAINT [FK_ContractSignature_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_ContractSignature_Signer] FOREIGN KEY ([ContractSignerId]) REFERENCES [tenant].[ContractSigner] ([ContractSignerId]),
    CONSTRAINT [FK_ContractSignature_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_ContractSignature_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_ContractSignature_Token] FOREIGN KEY ([ContractTokenId]) REFERENCES [auth].[ContractToken] ([ContractTokenId]),
    CONSTRAINT [CK_ContractSignature_Party] CHECK (([Party] = 'employee' AND [EmployeeId] IS NOT NULL AND [UserId] IS NULL)
                                                OR ([Party] = 'employer' AND [UserId] IS NOT NULL AND [EmployeeId] IS NULL)),
    CONSTRAINT [CK_ContractSignature_Method] CHECK (([Method] = 'drawn' AND [MarkFileKey] IS NOT NULL AND [MarkHash] IS NOT NULL)
                                                 OR ([Method] = 'typed' AND [MarkFileKey] IS NULL)),
    CONSTRAINT [CK_ContractSignature_NameEntry] CHECK ([NameEntry] IN ('typed', 'kept')),
    CONSTRAINT [CK_ContractSignature_Culture] CHECK ([Culture] IN ('en', 'fr'))
);
GO

-- Foreign key lookups (deleting a person, a user, a link or a business) seek instead of scanning the table.
CREATE NONCLUSTERED INDEX [IX_ContractSignature_Tenant] ON [tenant].[ContractSignature] ([TenantId]);
GO

CREATE NONCLUSTERED INDEX [IX_ContractSignature_Employee] ON [tenant].[ContractSignature] ([EmployeeId]) WHERE [EmployeeId] IS NOT NULL;
GO

CREATE NONCLUSTERED INDEX [IX_ContractSignature_User] ON [tenant].[ContractSignature] ([UserId]) WHERE [UserId] IS NOT NULL;
GO

CREATE NONCLUSTERED INDEX [IX_ContractSignature_Token] ON [tenant].[ContractSignature] ([ContractTokenId]) WHERE [ContractTokenId] IS NOT NULL;
