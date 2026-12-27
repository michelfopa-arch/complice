-- A person's request to see, copy or correct their personal information (roadmap #92, Québec businesses only): what the
-- owner needs to follow the 30 days to answer. Deliberately small: a reference the owner chooses, who asks, what for, the
-- dates, the answer and a note. Only the owner sees the list.
-- AnsweredOn and Answer go together: both NULL while the request is open.
CREATE TABLE [tenant].[PrivacyRequest]
(
    [PrivacyRequestId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]         INT            NOT NULL,
    [Reference]        NVARCHAR(40)   NOT NULL,
    [RequesterKind]    VARCHAR(20)    NOT NULL,
    [RequestKind]      VARCHAR(10)    NOT NULL,
    [ReceivedOn]       DATE           NOT NULL,
    [AnsweredOn]       DATE           NULL,
    [Answer]           VARCHAR(10)    NULL,
    [Notes]            NVARCHAR(1000) NULL,
    [CreatedByUserId]  INT            NOT NULL,
    [CreatedUtc]       DATETIME2(0)   NOT NULL CONSTRAINT [DF_PrivacyRequest_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedUtc]       DATETIME2(0)   NOT NULL CONSTRAINT [DF_PrivacyRequest_UpdatedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PrivacyRequest] PRIMARY KEY CLUSTERED ([PrivacyRequestId]),
    CONSTRAINT [FK_PrivacyRequest_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_PrivacyRequest_CreatedBy] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_PrivacyRequest_Requester] CHECK ([RequesterKind] IN ('staff', 'former_staff', 'applicant', 'customer', 'other')),
    CONSTRAINT [CK_PrivacyRequest_Kind] CHECK ([RequestKind] IN ('see', 'copy', 'correct')),
    CONSTRAINT [CK_PrivacyRequest_Answer] CHECK (
        ([AnsweredOn] IS NULL AND [Answer] IS NULL)
        OR ([AnsweredOn] IS NOT NULL AND [Answer] IS NOT NULL AND [Answer] IN ('granted', 'partly', 'refused') AND [AnsweredOn] >= [ReceivedOn]))
);
GO
CREATE NONCLUSTERED INDEX [IX_PrivacyRequest_Tenant] ON [tenant].[PrivacyRequest] ([TenantId], [ReceivedOn]);
