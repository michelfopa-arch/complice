-- The people a business names once and every policy form prefills from (roadmap #87).
-- One row per role. Current settings, updated in place: the proof is the snapshot in tenant.AdoptedPolicy.ValuesJson,
-- not this table. RoleCode: 'signer' (adopts and signs the policies), 'complaints' (receives reports and complaints;
-- also answers questions about the Ontario disconnecting and monitoring policies), 'alternate' (second person, if
-- the first is involved), 'privacy_officer' (Québec, person in charge of the protection of personal information).
-- SameAsRole: 'complaints' or 'privacy_officer' may say "same person as the signer"; the other columns are then NULL.
-- Position: a code from rules.Position, whose names are copied into PositionEn/Fr when saved, or free text in one or
-- both languages.
CREATE TABLE [tenant].[KeyPerson]
(
    [TenantId]        INT            NOT NULL,
    [RoleCode]        VARCHAR(20)    NOT NULL,
    [SameAsRole]      VARCHAR(20)    NULL,
    [FullName]        NVARCHAR(100)  NULL,
    [PositionCode]    VARCHAR(40)    NULL,
    [PositionEn]      NVARCHAR(100)  NULL,
    [PositionFr]      NVARCHAR(100)  NULL,
    [Contact]         NVARCHAR(200)  NULL,          -- privacy officer only: published email address or phone number
    [UpdatedUtc]      DATETIME2(0)   NOT NULL CONSTRAINT [DF_KeyPerson_UpdatedUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedByUserId] INT            NOT NULL,
    CONSTRAINT [PK_KeyPerson] PRIMARY KEY CLUSTERED ([TenantId], [RoleCode]),
    CONSTRAINT [FK_KeyPerson_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_KeyPerson_Position] FOREIGN KEY ([PositionCode]) REFERENCES [rules].[Position] ([PositionCode]),
    CONSTRAINT [FK_KeyPerson_UpdatedBy] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_KeyPerson_Role] CHECK ([RoleCode] IN ('signer', 'complaints', 'alternate', 'privacy_officer')),
    CONSTRAINT [CK_KeyPerson_SameAs] CHECK (
        ([SameAsRole] IS NULL AND [FullName] IS NOT NULL)
        OR ([SameAsRole] = 'signer' AND [RoleCode] IN ('complaints', 'privacy_officer')
            AND [FullName] IS NULL AND [PositionCode] IS NULL AND [PositionEn] IS NULL AND [PositionFr] IS NULL))
);
