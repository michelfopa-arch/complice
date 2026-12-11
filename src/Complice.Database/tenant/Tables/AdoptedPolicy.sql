-- A business adopted a template version with its own answers (AD-6, AD-7). Insert-only:
-- adopting again, after a change or a new version, adds a row. The latest row is the policy in force.
-- The exact text can always be rebuilt from the immutable version and ValuesJson.
CREATE TABLE [tenant].[AdoptedPolicy]
(
    [AdoptedPolicyId]   INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]          INT            NOT NULL,
    [TemplateVersionId] INT            NOT NULL,
    [ValuesJson]        NVARCHAR(MAX)  NOT NULL,
    [AdoptedOn]         DATE           NOT NULL,
    [AdoptedUtc]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_AdoptedPolicy_AdoptedUtc] DEFAULT (SYSUTCDATETIME()),
    [AdoptedByUserId]   INT            NOT NULL,
    -- SHA-256 of the policy text in each language without its adoption date (the "dated" line is the
    -- only part a new adoption always changes). Equal hashes mean the same wording: a signature of an
    -- earlier adoption in that language still counts (tenant.fn_SignaturesInForce). NULL before 2026-12-11.
    [ContentHashEn]     BINARY(32)     NULL,
    [ContentHashFr]     BINARY(32)     NULL,
    CONSTRAINT [PK_AdoptedPolicy] PRIMARY KEY CLUSTERED ([AdoptedPolicyId]),
    CONSTRAINT [FK_AdoptedPolicy_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_AdoptedPolicy_TemplateVersion] FOREIGN KEY ([TemplateVersionId]) REFERENCES [rules].[TemplateVersion] ([TemplateVersionId]),
    CONSTRAINT [FK_AdoptedPolicy_AppUser] FOREIGN KEY ([AdoptedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_AdoptedPolicy_ValuesJson] CHECK (ISJSON([ValuesJson]) = 1)
);
GO

CREATE NONCLUSTERED INDEX [IX_AdoptedPolicy_Tenant] ON [tenant].[AdoptedPolicy] ([TenantId], [TemplateVersionId], [AdoptedPolicyId]);
