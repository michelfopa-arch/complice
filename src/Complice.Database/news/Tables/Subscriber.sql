-- People who asked for the "What changed in Ontario law" newsletter (Canada's anti-spam law, CASL).
-- Status: P = asked, waiting for the email confirmation; C = confirmed; U = unsubscribed.
-- The row is the consent record: when it was asked for (RequestedUtc), the words the person agreed to (ConsentText)
-- and when they confirmed (ConfirmedUtc). Unsubscribed rows are kept as proof and so no email goes to them.
-- Requests never confirmed are deleted after 30 days (news.Subscriber_Request).
CREATE TABLE [news].[Subscriber]
(
    [SubscriberId]        INT            IDENTITY (1, 1) NOT NULL,
    [Email]               NVARCHAR(256)  NOT NULL,
    [JurisdictionCode]    CHAR(2)        NOT NULL,
    [Culture]             CHAR(2)        NOT NULL,
    [Status]              CHAR(1)        NOT NULL CONSTRAINT [DF_Subscriber_Status] DEFAULT ('P'),
    [ConsentText]         NVARCHAR(1000) NOT NULL,
    [ConfirmTokenHash]    BINARY(32)     NULL,
    [ConfirmExpiresUtc]   DATETIME2(0)   NULL,
    [ConfirmationsSent]   TINYINT        NOT NULL CONSTRAINT [DF_Subscriber_ConfirmationsSent] DEFAULT (0),
    [LastConfirmationUtc] DATETIME2(0)   NULL,
    [UnsubscribeToken]    VARCHAR(64)    NULL,
    [RequestedUtc]        DATETIME2(0)   NOT NULL,
    [ConfirmedUtc]        DATETIME2(0)   NULL,
    [UnsubscribedUtc]     DATETIME2(0)   NULL,
    CONSTRAINT [PK_Subscriber] PRIMARY KEY CLUSTERED ([SubscriberId]),
    CONSTRAINT [UQ_Subscriber_Email] UNIQUE ([Email], [JurisdictionCode]),
    CONSTRAINT [FK_Subscriber_Jurisdiction] FOREIGN KEY ([JurisdictionCode]) REFERENCES [rules].[Jurisdiction] ([JurisdictionCode]),
    CONSTRAINT [CK_Subscriber_Status] CHECK ([Status] IN ('P', 'C', 'U')),
    CONSTRAINT [CK_Subscriber_Culture] CHECK ([Culture] IN ('en', 'fr'))
);
GO

CREATE UNIQUE INDEX [IX_Subscriber_ConfirmTokenHash] ON [news].[Subscriber] ([ConfirmTokenHash]) WHERE [ConfirmTokenHash] IS NOT NULL;
GO

CREATE UNIQUE INDEX [IX_Subscriber_UnsubscribeToken] ON [news].[Subscriber] ([UnsubscribeToken]) WHERE [UnsubscribeToken] IS NOT NULL;
GO

CREATE INDEX [IX_Subscriber_Status] ON [news].[Subscriber] ([JurisdictionCode], [Status]);
