-- Messages sent from the help page's contact form (roadmap #15). Read by the operator (admin page, roadmap #17);
-- not under Row-Level Security. Deleted after 1 year by ops.Retention_Purge, or with the business when it is purged.
CREATE TABLE [ops].[ContactMessage]
(
    [ContactMessageId] INT            IDENTITY (1, 1) NOT NULL,
    [JurisdictionCode] CHAR(2)        NOT NULL,
    [Culture]          CHAR(2)        NOT NULL,
    [Topic]            VARCHAR(20)    NOT NULL,
    [Email]            NVARCHAR(256)  NOT NULL,
    [Name]             NVARCHAR(100)  NULL,
    [Message]          NVARCHAR(4000) NOT NULL,
    [PagePath]         NVARCHAR(200)  NULL,
    -- Set when the sender was signed in, so the reply can look at their account.
    [UserId]           INT            NULL,
    [TenantId]         INT            NULL,
    -- The error page's reference code when the person came from it (roadmap #43), to find the error in ops.AppError.
    [Reference]        CHAR(8)        NULL,
    -- N new, A answered, C closed without answer (spam).
    [Status]           CHAR(1)        NOT NULL CONSTRAINT [DF_ContactMessage_Status] DEFAULT ('N'),
    [CreatedUtc]       DATETIME2(0)   NOT NULL CONSTRAINT [DF_ContactMessage_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ContactMessage] PRIMARY KEY CLUSTERED ([ContactMessageId]),
    CONSTRAINT [CK_ContactMessage_Culture] CHECK ([Culture] IN ('en', 'fr')),
    CONSTRAINT [CK_ContactMessage_Topic] CHECK ([Topic] IN ('account', 'billing', 'policies', 'bug', 'rule', 'privacy', 'other')),
    CONSTRAINT [CK_ContactMessage_Status] CHECK ([Status] IN ('N', 'A', 'C'))
);
GO

CREATE INDEX [IX_ContactMessage_Email] ON [ops].[ContactMessage] ([Email], [CreatedUtc]);
GO

CREATE INDEX [IX_ContactMessage_CreatedUtc] ON [ops].[ContactMessage] ([CreatedUtc]);
GO

-- tenant.Tenant_Purge deletes a closed business's rows by TenantId, and deleting the business checks this column: without
-- this index both scanned (and locked) every business's rows, which made parallel purges deadlock (quality loop round 1).
CREATE INDEX [IX_ContactMessage_Tenant] ON [ops].[ContactMessage] ([TenantId]) WHERE [TenantId] IS NOT NULL;
