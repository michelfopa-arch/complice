-- The official source of an obligation: the law on e-Laws, or a government or WSIB guide.
-- UrlFr is null when the source has no French page: the English page is shown.
CREATE TABLE [rules].[ObligationSource]
(
    [ObligationId] INT            NOT NULL,
    [SortOrder]    INT            NOT NULL,
    [TitleEn]      NVARCHAR(300)  NOT NULL,
    [TitleFr]      NVARCHAR(300)  NOT NULL,
    [UrlEn]        NVARCHAR(500)  NOT NULL,
    [UrlFr]        NVARCHAR(500)  NULL,
    CONSTRAINT [PK_ObligationSource] PRIMARY KEY CLUSTERED ([ObligationId], [SortOrder]),
    CONSTRAINT [FK_ObligationSource_Obligation] FOREIGN KEY ([ObligationId]) REFERENCES [rules].[Obligation] ([ObligationId])
);
