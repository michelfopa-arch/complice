-- A PDF the owner uploaded to make one of the business's own policies (roadmap #109, step 1;
-- docs/design/own-policy-pdfs-2026-12-16.md). A waiting room, not a record: the owner edits the title and the language,
-- removes drafts (their file too) and adopts them all at once (tenant.OwnPolicyDraft_AdoptAll), which turns each into
-- an OwnPolicy with its first AdoptedPolicy and deletes the draft. Nothing here is signed or shown to employees.
-- Title: the file name without ".pdf", editable. Language: the document's language ('en', 'fr' or 'both').
-- FileKey/FileName/FileSize/PageCount/FileHash: the file as uploaded (file store, AD-8) and its SHA-256.
CREATE TABLE [tenant].[OwnPolicyDraft]
(
    [OwnPolicyDraftId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]         INT            NOT NULL,
    [Title]            NVARCHAR(200)  NOT NULL,
    [Language]         VARCHAR(4)     NOT NULL,
    [FileKey]          NVARCHAR(400)  NOT NULL,
    [FileName]         NVARCHAR(200)  NOT NULL,
    [FileSize]         INT            NOT NULL,
    [PageCount]        INT            NOT NULL,
    [FileHash]         BINARY(32)     NOT NULL,
    [CreatedUtc]       DATETIME2(0)   NOT NULL CONSTRAINT [DF_OwnPolicyDraft_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId]  INT            NOT NULL,
    CONSTRAINT [PK_OwnPolicyDraft] PRIMARY KEY CLUSTERED ([OwnPolicyDraftId]),
    CONSTRAINT [FK_OwnPolicyDraft_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_OwnPolicyDraft_CreatedBy] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_OwnPolicyDraft_Language] CHECK ([Language] IN ('en', 'fr', 'both')),
    CONSTRAINT [CK_OwnPolicyDraft_Pages] CHECK ([PageCount] BETWEEN 1 AND 50),
    CONSTRAINT [CK_OwnPolicyDraft_Size] CHECK ([FileSize] BETWEEN 1 AND 10485760)
);
GO

CREATE NONCLUSTERED INDEX [IX_OwnPolicyDraft_Tenant] ON [tenant].[OwnPolicyDraft] ([TenantId], [OwnPolicyDraftId]);
GO

-- Foreign key lookups (deleting a user) seek instead of scanning the table.
CREATE NONCLUSTERED INDEX [IX_OwnPolicyDraft_CreatedBy] ON [tenant].[OwnPolicyDraft] ([CreatedByUserId]);
