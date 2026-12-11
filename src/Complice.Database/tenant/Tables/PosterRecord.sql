-- What the business recorded about a poster: posted on a date, where, with an optional photo (FileKey: a
-- relative key in the file store, AD-8), or taken down (IsPosted = 0). Insert-only, like all evidence (AD-7):
-- the latest row for a poster is where it stands, the older rows are its history.
CREATE TABLE [tenant].[PosterRecord]
(
    [PosterRecordId]   INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]         INT            NOT NULL,
    [PosterCode]       VARCHAR(40)    NOT NULL,
    [IsPosted]         BIT            NOT NULL,
    [PostedOn]         DATE           NULL,
    [Location]         NVARCHAR(200)  NULL,
    [FileKey]          NVARCHAR(400)  NULL,
    [FileName]         NVARCHAR(200)  NULL,
    [ContentType]      VARCHAR(100)   NULL,
    [RecordedUtc]      DATETIME2(0)   NOT NULL CONSTRAINT [DF_PosterRecord_RecordedUtc] DEFAULT (SYSUTCDATETIME()),
    [RecordedByUserId] INT            NOT NULL,
    CONSTRAINT [PK_PosterRecord] PRIMARY KEY CLUSTERED ([PosterRecordId]),
    CONSTRAINT [FK_PosterRecord_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_PosterRecord_RecordedBy] FOREIGN KEY ([RecordedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_PosterRecord_Posted] CHECK (([IsPosted] = 1 AND [PostedOn] IS NOT NULL)
                                            OR ([IsPosted] = 0 AND [PostedOn] IS NULL AND [Location] IS NULL AND [FileKey] IS NULL)),
    CONSTRAINT [CK_PosterRecord_File] CHECK (([FileKey] IS NULL AND [FileName] IS NULL AND [ContentType] IS NULL)
                                          OR ([FileKey] IS NOT NULL AND [FileName] IS NOT NULL AND [ContentType] IS NOT NULL))
);
GO

CREATE NONCLUSTERED INDEX [IX_PosterRecord_Tenant] ON [tenant].[PosterRecord] ([TenantId], [PosterCode], [PosterRecordId]);
