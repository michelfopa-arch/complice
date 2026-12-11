-- Questions visitors suggest for new public pages (roadmap #10). Frequent ones become guides.
-- No name or email is asked for; the form tells people not to include personal information.
-- Status: N = new, P = published as a page (PublishedPath), D = dismissed.
CREATE TABLE [ops].[QuestionSuggestion]
(
    [QuestionSuggestionId] INT            IDENTITY (1, 1) NOT NULL,
    [JurisdictionCode]     CHAR(2)        NOT NULL,
    [Culture]              CHAR(2)        NOT NULL,
    [Question]             NVARCHAR(1000) NOT NULL,
    [PagePath]             NVARCHAR(200)  NULL,
    [Status]               CHAR(1)        NOT NULL CONSTRAINT [DF_QuestionSuggestion_Status] DEFAULT ('N'),
    [PublishedPath]        NVARCHAR(200)  NULL,
    [CreatedUtc]           DATETIME2(0)   NOT NULL CONSTRAINT [DF_QuestionSuggestion_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_QuestionSuggestion] PRIMARY KEY CLUSTERED ([QuestionSuggestionId]),
    CONSTRAINT [FK_QuestionSuggestion_Jurisdiction] FOREIGN KEY ([JurisdictionCode]) REFERENCES [rules].[Jurisdiction] ([JurisdictionCode]),
    CONSTRAINT [CK_QuestionSuggestion_Status] CHECK ([Status] IN ('N', 'P', 'D')),
    CONSTRAINT [CK_QuestionSuggestion_Culture] CHECK ([Culture] IN ('en', 'fr'))
);
GO

CREATE INDEX [IX_QuestionSuggestion_CreatedUtc] ON [ops].[QuestionSuggestion] ([CreatedUtc]);
