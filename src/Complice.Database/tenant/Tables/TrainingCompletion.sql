-- A person took an imported training through their link and confirmed with their typed name (roadmap #39). Insert-only,
-- the same standard as tenant.Acknowledgment: no procedure updates or deletes it (only tenant.Tenant_Purge, when the
-- business's data is deleted). ContentHash: the version's fingerprint at completion. OpenedUtc: the first open of that
-- version (the file, the play button or the outside link); Complice cannot tell how much was read or watched.
-- QuizJson: {"questions":n,"firstTryRight":n,"answers":[...]}, NULL without a quiz. Culture: the page's language.
CREATE TABLE [tenant].[TrainingCompletion]
(
    [TrainingCompletionId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]             INT            NOT NULL,
    [EmployeeId]           INT            NOT NULL,
    [OwnTrainingVersionId] INT            NOT NULL,
    [SigningTokenId]       INT            NULL,
    [OpenedUtc]            DATETIME2(0)   NOT NULL,
    [CompletedUtc]         DATETIME2(0)   NOT NULL CONSTRAINT [DF_TrainingCompletion_CompletedUtc] DEFAULT (SYSUTCDATETIME()),
    [TypedName]            NVARCHAR(200)  NOT NULL,
    [NameEntry]            VARCHAR(5)     NULL,
    [Culture]              CHAR(2)        NOT NULL,
    [ContentHash]          BINARY(32)     NOT NULL,
    [QuizJson]             NVARCHAR(4000) NULL,
    [IpAddress]            VARCHAR(45)    NULL,
    [UserAgent]            NVARCHAR(500)  NULL,
    CONSTRAINT [PK_TrainingCompletion] PRIMARY KEY CLUSTERED ([TrainingCompletionId]),
    CONSTRAINT [FK_TrainingCompletion_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_TrainingCompletion_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_TrainingCompletion_Version] FOREIGN KEY ([OwnTrainingVersionId]) REFERENCES [tenant].[OwnTrainingVersion] ([OwnTrainingVersionId]),
    CONSTRAINT [FK_TrainingCompletion_SigningToken] FOREIGN KEY ([SigningTokenId]) REFERENCES [auth].[SigningToken] ([SigningTokenId]),
    CONSTRAINT [CK_TrainingCompletion_Culture] CHECK ([Culture] IN ('en', 'fr')),
    CONSTRAINT [CK_TrainingCompletion_NameEntry] CHECK ([NameEntry] IS NULL OR [NameEntry] IN ('typed', 'kept')),
    CONSTRAINT [CK_TrainingCompletion_QuizJson] CHECK ([QuizJson] IS NULL OR ISJSON([QuizJson]) = 1)
);
GO

CREATE NONCLUSTERED INDEX [IX_TrainingCompletion_Employee] ON [tenant].[TrainingCompletion] ([TenantId], [EmployeeId], [OwnTrainingVersionId]);
GO

-- For the foreign keys (deletes check them by these columns).
CREATE NONCLUSTERED INDEX [IX_TrainingCompletion_EmployeeId] ON [tenant].[TrainingCompletion] ([EmployeeId]);
GO

CREATE NONCLUSTERED INDEX [IX_TrainingCompletion_Version] ON [tenant].[TrainingCompletion] ([OwnTrainingVersionId]);
GO

CREATE NONCLUSTERED INDEX [IX_TrainingCompletion_SigningToken] ON [tenant].[TrainingCompletion] ([SigningTokenId]) WHERE [SigningTokenId] IS NOT NULL;
