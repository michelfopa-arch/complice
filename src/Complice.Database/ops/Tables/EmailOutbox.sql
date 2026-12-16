-- Emails waiting to be sent by the background service (AD-9).
-- Status: P = pending, C = claimed by a sender, S = sent, F = failed for good.
-- Sensitive emails (sign-in codes) have their bodies cleared once sent or abandoned.
CREATE TABLE [ops].[EmailOutbox]
(
    [EmailOutboxId]  INT            IDENTITY (1, 1) NOT NULL,
    [ToAddress]      NVARCHAR(256)  NOT NULL,
    [Subject]        NVARCHAR(400)  NOT NULL,
    [HtmlBody]       NVARCHAR(MAX)  NULL,
    [TextBody]       NVARCHAR(MAX)  NULL,
    [IsSensitive]    BIT            NOT NULL CONSTRAINT [DF_EmailOutbox_IsSensitive] DEFAULT (0),
    [Status]         CHAR(1)        NOT NULL CONSTRAINT [DF_EmailOutbox_Status] DEFAULT ('P'),
    [CreatedUtc]     DATETIME2(0)   NOT NULL CONSTRAINT [DF_EmailOutbox_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [NextAttemptUtc] DATETIME2(0)   NOT NULL CONSTRAINT [DF_EmailOutbox_NextAttemptUtc] DEFAULT (SYSUTCDATETIME()),
    [ClaimedUtc]     DATETIME2(0)   NULL,
    [SentUtc]        DATETIME2(0)   NULL,
    [FailedAttempts] TINYINT        NOT NULL CONSTRAINT [DF_EmailOutbox_FailedAttempts] DEFAULT (0),
    [LastError]      NVARCHAR(1000) NULL,
    -- Newsletter emails only: the one-click unsubscribe address, sent as the List-Unsubscribe header (RFC 8058).
    [ListUnsubscribeUrl] NVARCHAR(400) NULL,
    -- The province the email belongs to: it is sent from that province's domain (Email:FromAddresses, AD-34). NULL: Email:FromAddress.
    [JurisdictionCode] CHAR(2) NULL,
    -- NH-07: the business an email to its staff is sent for; the sender name reads "{FromName} via Complice" where the
    -- provider allows it (File and Smtp; Azure Communication Services uses the name set on the sender address). NULL: Complice.
    [FromName] NVARCHAR(200) NULL,
    -- Roadmap #102: one file attached from the file store (a signed contract to keep), read when the email is sent.
    -- AttachmentFileKey is a relative key (AD-8); the file stays in the business's storage, never in this table.
    [AttachmentFileKey]     NVARCHAR(400) NULL,
    [AttachmentName]        NVARCHAR(200) NULL,
    [AttachmentContentType] VARCHAR(100)  NULL,
    CONSTRAINT [PK_EmailOutbox] PRIMARY KEY CLUSTERED ([EmailOutboxId]),
    CONSTRAINT [CK_EmailOutbox_Status] CHECK ([Status] IN ('P', 'C', 'S', 'F'))
);
GO

CREATE NONCLUSTERED INDEX [IX_EmailOutbox_Status_NextAttemptUtc]
    ON [ops].[EmailOutbox] ([Status], [NextAttemptUtc]);
