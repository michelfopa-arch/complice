-- A question the business answers at setup (headcount, sector...). Asked per jurisdiction.
-- Answers switch obligations on or off in the rules engine. Texts in English and French (AD-15).
CREATE TABLE [rules].[ProfileQuestion]
(
    [JurisdictionCode] CHAR(2)        NOT NULL,
    [QuestionCode]     VARCHAR(40)    NOT NULL,
    [SortOrder]        INT            NOT NULL,
    [TextEn]           NVARCHAR(300)  NOT NULL,
    [TextFr]           NVARCHAR(300)  NOT NULL,
    [HintEn]           NVARCHAR(300)  NULL,
    [HintFr]           NVARCHAR(300)  NULL,
    [WhyEn]            NVARCHAR(500)  NOT NULL,
    [WhyFr]            NVARCHAR(500)  NOT NULL,
    [IsActive]         BIT            NOT NULL CONSTRAINT [DF_ProfileQuestion_IsActive] DEFAULT (1),
    CONSTRAINT [PK_ProfileQuestion] PRIMARY KEY CLUSTERED ([JurisdictionCode], [QuestionCode]),
    CONSTRAINT [FK_ProfileQuestion_Jurisdiction] FOREIGN KEY ([JurisdictionCode]) REFERENCES [rules].[Jurisdiction] ([JurisdictionCode])
);
