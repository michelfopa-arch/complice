-- "Email me this result" from the free tools (roadmap #11). One row per email sent, kept 30 days to limit
-- how many results one address can receive. Only a SHA-256 hash of the address is stored here; the email itself
-- goes through ops.EmailOutbox as sensitive, so its body (wages, results) is cleared once sent.
CREATE TABLE [ops].[ToolEmail]
(
    [ToolEmailId]      INT          IDENTITY (1, 1) NOT NULL,
    [EmailHash]        BINARY(32)   NOT NULL,
    [ToolCode]         VARCHAR(30)  NOT NULL,
    [JurisdictionCode] CHAR(2)      NOT NULL,
    [Culture]          CHAR(2)      NOT NULL,
    [CreatedUtc]       DATETIME2(0) NOT NULL CONSTRAINT [DF_ToolEmail_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ToolEmail] PRIMARY KEY CLUSTERED ([ToolEmailId]),
    CONSTRAINT [CK_ToolEmail_Culture] CHECK ([Culture] IN ('en', 'fr'))
);
GO

CREATE INDEX [IX_ToolEmail_EmailHash] ON [ops].[ToolEmail] ([EmailHash], [CreatedUtc]);
GO

CREATE INDEX [IX_ToolEmail_CreatedUtc] ON [ops].[ToolEmail] ([CreatedUtc]);
