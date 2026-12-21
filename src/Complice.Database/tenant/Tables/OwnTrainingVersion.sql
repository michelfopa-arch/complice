-- One published version of an imported training (roadmap #39). Insert-only: a save that changes the title, the file,
-- the link, the language or the quiz adds a row; the latest row is the training as it is now. Never edited, so a
-- completion always points to exactly what the person saw.
-- Kind 'pdf': the file in the business's folder of the file store (FileKey, AD-8), its SHA-256 at upload (FileSha256,
-- checked before every read) and its page count when it could be read. Kind 'video': the link the owner gave and its
-- host (youtube, vimeo or other); Complice keeps the link, not the video.
-- QuizJson (stable metadata, CLAUDE.md): [{"q":"...","choices":["...","..."],"right":0}], 0 to 5 questions written by
-- the owner. ContentHash: SHA-256 of the canonical JSON of title, culture, kind, file hash or link, and quiz
-- (Complice.Core.Training.OwnTrainingContent.Hash).
CREATE TABLE [tenant].[OwnTrainingVersion]
(
    [OwnTrainingVersionId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]             INT            NOT NULL,
    [OwnTrainingId]        INT            NOT NULL,
    [Title]                NVARCHAR(200)  NOT NULL,
    [Culture]              CHAR(2)        NOT NULL,
    [Kind]                 VARCHAR(5)     NOT NULL,
    [FileKey]              NVARCHAR(400)  NULL,
    [FileName]             NVARCHAR(200)  NULL,
    [FileSha256]           BINARY(32)     NULL,
    [FileBytes]            INT            NULL,
    [PageCount]            INT            NULL,
    [VideoUrl]             NVARCHAR(500)  NULL,
    [VideoHost]            VARCHAR(10)    NULL,
    [QuizJson]             NVARCHAR(4000) NULL,
    [ContentHash]          BINARY(32)     NOT NULL,
    [CreatedUtc]           DATETIME2(0)   NOT NULL CONSTRAINT [DF_OwnTrainingVersion_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId]      INT            NOT NULL,
    CONSTRAINT [PK_OwnTrainingVersion] PRIMARY KEY CLUSTERED ([OwnTrainingVersionId]),
    CONSTRAINT [FK_OwnTrainingVersion_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_OwnTrainingVersion_OwnTraining] FOREIGN KEY ([OwnTrainingId]) REFERENCES [tenant].[OwnTraining] ([OwnTrainingId]),
    CONSTRAINT [FK_OwnTrainingVersion_CreatedBy] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_OwnTrainingVersion_Title] CHECK (LEN([Title]) >= 1),
    CONSTRAINT [CK_OwnTrainingVersion_Culture] CHECK ([Culture] IN ('en', 'fr')),
    CONSTRAINT [CK_OwnTrainingVersion_Kind] CHECK ([Kind] IN ('pdf', 'video')),
    CONSTRAINT [CK_OwnTrainingVersion_VideoHost] CHECK ([VideoHost] IS NULL OR [VideoHost] IN ('youtube', 'vimeo', 'other')),
    CONSTRAINT [CK_OwnTrainingVersion_QuizJson] CHECK ([QuizJson] IS NULL OR ISJSON([QuizJson]) = 1),
    CONSTRAINT [CK_OwnTrainingVersion_Content] CHECK (
        ([Kind] = 'pdf' AND [FileKey] IS NOT NULL AND [FileName] IS NOT NULL AND [FileSha256] IS NOT NULL
                        AND [VideoUrl] IS NULL AND [VideoHost] IS NULL)
        OR ([Kind] = 'video' AND [VideoUrl] IS NOT NULL AND [VideoHost] IS NOT NULL
                        AND [FileKey] IS NULL AND [FileName] IS NULL AND [FileSha256] IS NULL))
);
GO

CREATE NONCLUSTERED INDEX [IX_OwnTrainingVersion_Training] ON [tenant].[OwnTrainingVersion] ([TenantId], [OwnTrainingId], [OwnTrainingVersionId] DESC);
GO

-- For the foreign key (deletes check it by this column).
CREATE NONCLUSTERED INDEX [IX_OwnTrainingVersion_OwnTrainingId] ON [tenant].[OwnTrainingVersion] ([OwnTrainingId]);
