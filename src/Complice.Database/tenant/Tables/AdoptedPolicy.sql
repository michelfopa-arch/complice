-- A business adopted a template version with its own answers (AD-6, AD-7). Insert-only:
-- adopting again, after a change or a new version, adds a row. The latest row is the policy in force.
-- The exact text can always be rebuilt from the immutable version and ValuesJson.
-- A policy the business wrote itself (tenant.OwnPolicy, roadmap #40) has OwnPolicyId instead of TemplateVersionId,
-- and its text in TitleEn/TitleFr/BodyEn/BodyFr (one language may be empty: the other one is shown).
CREATE TABLE [tenant].[AdoptedPolicy]
(
    [AdoptedPolicyId]   INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]          INT            NOT NULL,
    [TemplateVersionId] INT            NULL,
    [ValuesJson]        NVARCHAR(MAX)  NOT NULL,
    [AdoptedOn]         DATE           NOT NULL,
    [AdoptedUtc]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_AdoptedPolicy_AdoptedUtc] DEFAULT (SYSUTCDATETIME()),
    [AdoptedByUserId]   INT            NOT NULL,
    -- SHA-256 of the policy text in each language without its adoption date (the "dated" line is the
    -- only part a new adoption always changes). Equal hashes mean the same wording: a signature of an
    -- earlier adoption in that language still counts (tenant.fn_SignaturesInForce). NULL before 2026-12-11.
    [ContentHashEn]     BINARY(32)     NULL,
    [ContentHashFr]     BINARY(32)     NULL,
    [OwnPolicyId]       INT            NULL,
    [TitleEn]           NVARCHAR(200)  NULL,
    [TitleFr]           NVARCHAR(200)  NULL,
    [BodyEn]            NVARCHAR(MAX)  NULL,
    [BodyFr]            NVARCHAR(MAX)  NULL,
    -- Roadmap #87, to measure the time to adopt: when the form was first opened for this adoption (the time the page
    -- was first shown), and how it was adopted ('form': the policy page; 'guided': the guided pass). NULL before #87
    -- and for a policy the business wrote itself.
    [FormOpenedUtc]     DATETIME2(0)   NULL,
    [AdoptedVia]        VARCHAR(10)    NULL,
    -- Roadmap #109 (docs/design/own-policy-pdfs-2026-12-16.md): an own policy that is a PDF the business uploaded. The
    -- file as uploaded (FileKey in the file store, AD-8), its name, size, pages and SHA-256 (FileHash). Its title is in
    -- the document's languages and it has no body. Employees sign the file: their DocumentHash is FileHash.
    [FileKey]           NVARCHAR(400)  NULL,
    [FileName]          NVARCHAR(200)  NULL,
    [FileSize]          INT            NULL,
    [PageCount]         INT            NULL,
    [FileHash]          BINARY(32)     NULL,
    CONSTRAINT [PK_AdoptedPolicy] PRIMARY KEY CLUSTERED ([AdoptedPolicyId]),
    CONSTRAINT [FK_AdoptedPolicy_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_AdoptedPolicy_TemplateVersion] FOREIGN KEY ([TemplateVersionId]) REFERENCES [rules].[TemplateVersion] ([TemplateVersionId]),
    CONSTRAINT [FK_AdoptedPolicy_OwnPolicy] FOREIGN KEY ([OwnPolicyId]) REFERENCES [tenant].[OwnPolicy] ([OwnPolicyId]),
    CONSTRAINT [FK_AdoptedPolicy_AppUser] FOREIGN KEY ([AdoptedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_AdoptedPolicy_ValuesJson] CHECK (ISJSON([ValuesJson]) = 1),
    CONSTRAINT [CK_AdoptedPolicy_AdoptedVia] CHECK ([AdoptedVia] IN ('form', 'guided')),
    -- Either a template version, or the business's own text with a title and a body in at least one language, or the
    -- business's own PDF with a title in at least one language and no body (roadmap #109).
    CONSTRAINT [CK_AdoptedPolicy_Kind] CHECK (
        ([TemplateVersionId] IS NOT NULL AND [OwnPolicyId] IS NULL AND [FileKey] IS NULL)
        OR ([TemplateVersionId] IS NULL AND [OwnPolicyId] IS NOT NULL AND [FileKey] IS NULL
            AND (([TitleEn] IS NOT NULL AND [BodyEn] IS NOT NULL) OR ([TitleFr] IS NOT NULL AND [BodyFr] IS NOT NULL)))
        OR ([TemplateVersionId] IS NULL AND [OwnPolicyId] IS NOT NULL AND [FileKey] IS NOT NULL
            AND [BodyEn] IS NULL AND [BodyFr] IS NULL AND ([TitleEn] IS NOT NULL OR [TitleFr] IS NOT NULL))),
    -- The file's facts are all there, or none (the limits of tenant.Contract).
    CONSTRAINT [CK_AdoptedPolicy_File] CHECK (
        ([FileKey] IS NULL AND [FileName] IS NULL AND [FileSize] IS NULL AND [PageCount] IS NULL AND [FileHash] IS NULL)
        OR ([FileKey] IS NOT NULL AND [FileName] IS NOT NULL AND [FileSize] BETWEEN 1 AND 10485760
            AND [PageCount] BETWEEN 1 AND 50 AND [FileHash] IS NOT NULL))
);
GO

CREATE NONCLUSTERED INDEX [IX_AdoptedPolicy_Tenant] ON [tenant].[AdoptedPolicy] ([TenantId], [TemplateVersionId], [AdoptedPolicyId]);
GO

CREATE NONCLUSTERED INDEX [IX_AdoptedPolicy_OwnPolicy] ON [tenant].[AdoptedPolicy] ([TenantId], [OwnPolicyId], [AdoptedPolicyId]) WHERE [OwnPolicyId] IS NOT NULL;
GO

-- Deleting a row checks the foreign keys that point to it: without an index on the pointing column the check scans the
-- whole table and waits on other businesses' locked rows, which made parallel deletes deadlock (quality loop round 1).
CREATE NONCLUSTERED INDEX [IX_AdoptedPolicy_OwnPolicyId] ON [tenant].[AdoptedPolicy] ([OwnPolicyId]) WHERE [OwnPolicyId] IS NOT NULL;
