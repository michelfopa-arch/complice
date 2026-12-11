-- Something a law asks the business to post where workers can see it: a ministry poster, a copy of an Act,
-- or the business's own policy. ObligationCode: the obligation it helps meet; the poster is listed only
-- when that obligation applies. AlsoNeedsObligationCode: an extra condition, an obligation that must also
-- apply (the violence and harassment policies must be posted only with more than 5 workers, the same
-- condition as the written health and safety policy). SourceUrlEn/Fr: where to get the poster.
CREATE TABLE [rules].[Poster]
(
    [JurisdictionCode]        CHAR(2)        NOT NULL,
    [PosterCode]              VARCHAR(40)    NOT NULL,
    [ObligationCode]          VARCHAR(60)    NOT NULL,
    [AlsoNeedsObligationCode] VARCHAR(60)    NULL,
    [SortOrder]               INT            NOT NULL,
    [TitleEn]                 NVARCHAR(200)  NOT NULL,
    [TitleFr]                 NVARCHAR(200)  NOT NULL,
    [HintEn]                  NVARCHAR(400)  NOT NULL,
    [HintFr]                  NVARCHAR(400)  NOT NULL,
    [SourceUrlEn]             NVARCHAR(400)  NULL,
    [SourceUrlFr]             NVARCHAR(400)  NULL,
    CONSTRAINT [PK_Poster] PRIMARY KEY CLUSTERED ([JurisdictionCode], [PosterCode]),
    CONSTRAINT [FK_Poster_Jurisdiction] FOREIGN KEY ([JurisdictionCode]) REFERENCES [rules].[Jurisdiction] ([JurisdictionCode])
);
