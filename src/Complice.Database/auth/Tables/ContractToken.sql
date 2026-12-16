-- A link that lets one person sign their copy of a contract (roadmap #102), without an account. The same rules as
-- auth.SigningToken (policies), kept apart so the per-person policy links, their reminders and renewals are not
-- changed: only the SHA-256 of the token is stored; not under Row-Level Security (looked up before the business is
-- known, auth.ContractToken_Find). Channel: 'email' (emailed by Complice, SentTo copied), 'shown' (shown to the owner
-- as a link or QR code), 'reminder' (an automatic reminder of an emailed link, ReminderOfTokenId) or 'copy' (sent with the
-- signed copy when the file is too large to attach: it only downloads that copy). UsedUtc: the
-- person signed through it. The link stops when it expires, when the contract is archived or the person archived.
CREATE TABLE [auth].[ContractToken]
(
    [ContractTokenId]   INT            IDENTITY (1, 1) NOT NULL,
    [TokenHash]         BINARY(32)     NOT NULL,
    [TenantId]          INT            NOT NULL,
    [ContractSignerId]  INT            NOT NULL,
    [EmployeeId]        INT            NOT NULL,
    [CreatedUtc]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_ContractToken_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [ExpiresUtc]        DATETIME2(0)   NOT NULL,
    [UsedUtc]           DATETIME2(0)   NULL,
    [CreatedByUserId]   INT            NOT NULL,
    [Channel]           VARCHAR(10)    NOT NULL,
    [SentTo]            NVARCHAR(256)  NULL,
    [ReminderOfTokenId] INT            NULL,
    CONSTRAINT [PK_ContractToken] PRIMARY KEY CLUSTERED ([ContractTokenId]),
    CONSTRAINT [UQ_ContractToken_Hash] UNIQUE ([TokenHash]),
    CONSTRAINT [FK_ContractToken_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_ContractToken_Signer] FOREIGN KEY ([ContractSignerId]) REFERENCES [tenant].[ContractSigner] ([ContractSignerId]),
    CONSTRAINT [FK_ContractToken_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_ContractToken_AppUser] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_ContractToken_ReminderOf] FOREIGN KEY ([ReminderOfTokenId]) REFERENCES [auth].[ContractToken] ([ContractTokenId]),
    CONSTRAINT [CK_ContractToken_Channel] CHECK ([Channel] IN ('email', 'shown', 'reminder', 'copy'))
);
GO

CREATE NONCLUSTERED INDEX [IX_ContractToken_Signer] ON [auth].[ContractToken] ([TenantId], [ContractSignerId], [CreatedUtc]);
GO

CREATE NONCLUSTERED INDEX [IX_ContractToken_ReminderOf] ON [auth].[ContractToken] ([ReminderOfTokenId]) WHERE [ReminderOfTokenId] IS NOT NULL;
GO

-- Foreign key lookups (deleting a person or a user) seek instead of scanning the table.
CREATE NONCLUSTERED INDEX [IX_ContractToken_Employee] ON [auth].[ContractToken] ([EmployeeId]);
GO

CREATE NONCLUSTERED INDEX [IX_ContractToken_CreatedBy] ON [auth].[ContractToken] ([CreatedByUserId]) WHERE [CreatedByUserId] IS NOT NULL;
GO

-- Deleting a row checks the foreign keys that point to it: without an index on the pointing column the check scans the
-- whole table and waits on other businesses' locked rows, which made parallel deletes deadlock (quality loop round 1).
CREATE NONCLUSTERED INDEX [IX_ContractToken_ContractSigner] ON [auth].[ContractToken] ([ContractSignerId]);
