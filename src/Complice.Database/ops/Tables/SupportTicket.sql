-- Support tickets (roadmap #80): one per message that reaches the support mailbox (support@ and privacy@ of both
-- provinces land in it), and one per contact-form message or pilot application, which stay in their own tables
-- (ContactMessageId, PilotApplicationId: their text is not copied here). Made by the web app's SupportWorker.
-- Operator-level, like the other ops tables: not under Row-Level Security, and never shown to businesses. TenantId and
-- UserId only say which account the sender's address belongs to.
-- Body: the email's text, kept 90 days for the draft and the operator, then cleared by ops.Retention_Purge; the whole
-- ticket is deleted after 1 year, or with the business when it is purged (tenant.Tenant_Purge).
CREATE TABLE [ops].[SupportTicket]
(
    [SupportTicketId]    INT            IDENTITY (1, 1) NOT NULL,
    -- mail: read from the mailbox; contact: the help page's form; pilot: a pilot application.
    [Source]             VARCHAR(10)    NOT NULL,
    [ReceivedUtc]        DATETIME2(0)   NOT NULL,
    [FromAddress]        NVARCHAR(256)  NOT NULL,
    [FromName]           NVARCHAR(200)  NULL,
    -- The address the message was sent to (an alias such as privacy@compliceontario.ca); NULL for the forms.
    [ToAddress]          NVARCHAR(256)  NULL,
    [Subject]            NVARCHAR(400)  NULL,
    -- The account whose sign-in email is the sender's address, when there is one.
    [UserId]             INT            NULL,
    [TenantId]           INT            NULL,
    -- ON or QC: the matched business's province, else the domain the message was sent to; NULL when neither says.
    [JurisdictionCode]   CHAR(2)        NULL,
    [Culture]            CHAR(2)        NOT NULL,
    [Category]           VARCHAR(10)    NOT NULL,
    -- Cannot sign in, payment failed, privacy request, complaint: the operator is emailed at once.
    [IsUrgent]           BIT            NOT NULL CONSTRAINT [DF_SupportTicket_IsUrgent] DEFAULT (0),
    -- Privacy, billing, complaint or legal: the draft is only an acknowledgement, a person writes the answer.
    [AckOnly]            BIT            NOT NULL CONSTRAINT [DF_SupportTicket_AckOnly] DEFAULT (0),
    [Status]             VARCHAR(10)    NOT NULL CONSTRAINT [DF_SupportTicket_Status] DEFAULT ('new'),
    [StatusUtc]          DATETIME2(0)   NOT NULL CONSTRAINT [DF_SupportTicket_StatusUtc] DEFAULT (SYSUTCDATETIME()),
    -- Microsoft Graph ids of the message and its conversation (a sent reply in the conversation answers the ticket).
    [GraphMessageId]     NVARCHAR(400)  NULL,
    [ConversationId]     NVARCHAR(400)  NULL,
    -- Outlook on the web link to the message.
    [WebLink]            NVARCHAR(1000) NULL,
    [ContactMessageId]   INT            NULL,
    [PilotApplicationId] INT            NULL,
    [Excerpt]            NVARCHAR(300)  NOT NULL,
    [Body]               NVARCHAR(MAX)  NULL,
    -- The reply draft in the mailbox: A an answer, K an acknowledgement only. Never sent by the app.
    [DraftKind]          CHAR(1)        NULL,
    [DraftMessageId]     NVARCHAR(400)  NULL,
    [DraftWebLink]       NVARCHAR(1000) NULL,
    [DraftedUtc]         DATETIME2(0)   NULL,
    [DraftAttempts]      TINYINT        NOT NULL CONSTRAINT [DF_SupportTicket_DraftAttempts] DEFAULT (0),
    [DraftError]         NVARCHAR(400)  NULL,
    [CreatedUtc]         DATETIME2(0)   NOT NULL CONSTRAINT [DF_SupportTicket_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_SupportTicket] PRIMARY KEY CLUSTERED ([SupportTicketId]),
    CONSTRAINT [CK_SupportTicket_Source] CHECK ([Source] IN ('mail', 'contact', 'pilot')),
    CONSTRAINT [CK_SupportTicket_Culture] CHECK ([Culture] IN ('en', 'fr')),
    CONSTRAINT [CK_SupportTicket_Category] CHECK ([Category] IN ('howto', 'bug', 'billing', 'privacy', 'complaint', 'other')),
    CONSTRAINT [CK_SupportTicket_Status] CHECK ([Status] IN ('new', 'drafted', 'answered', 'closed')),
    CONSTRAINT [CK_SupportTicket_DraftKind] CHECK ([DraftKind] IS NULL OR [DraftKind] IN ('A', 'K')),
    CONSTRAINT [CK_SupportTicket_Origin] CHECK (
        ([Source] = 'mail' AND [GraphMessageId] IS NOT NULL AND [ContactMessageId] IS NULL AND [PilotApplicationId] IS NULL)
     OR ([Source] = 'contact' AND [ContactMessageId] IS NOT NULL AND [GraphMessageId] IS NULL AND [PilotApplicationId] IS NULL)
     OR ([Source] = 'pilot' AND [PilotApplicationId] IS NOT NULL AND [GraphMessageId] IS NULL AND [ContactMessageId] IS NULL))
);
GO

-- The same message twice (two polls, two app instances) makes one ticket.
CREATE UNIQUE INDEX [UQ_SupportTicket_GraphMessageId] ON [ops].[SupportTicket] ([GraphMessageId]) WHERE [GraphMessageId] IS NOT NULL;
GO

CREATE UNIQUE INDEX [UQ_SupportTicket_ContactMessageId] ON [ops].[SupportTicket] ([ContactMessageId]) WHERE [ContactMessageId] IS NOT NULL;
GO

CREATE UNIQUE INDEX [UQ_SupportTicket_PilotApplicationId] ON [ops].[SupportTicket] ([PilotApplicationId]) WHERE [PilotApplicationId] IS NOT NULL;
GO

CREATE INDEX [IX_SupportTicket_Status] ON [ops].[SupportTicket] ([Status], [ReceivedUtc]);
GO

CREATE INDEX [IX_SupportTicket_ReceivedUtc] ON [ops].[SupportTicket] ([ReceivedUtc]);
GO

CREATE INDEX [IX_SupportTicket_TenantId] ON [ops].[SupportTicket] ([TenantId]) WHERE [TenantId] IS NOT NULL;
