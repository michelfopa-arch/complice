-- One possible answer to a profile question. Every question is answered by picking one option.
CREATE TABLE [rules].[ProfileOption]
(
    [JurisdictionCode] CHAR(2)        NOT NULL,
    [QuestionCode]     VARCHAR(40)    NOT NULL,
    [OptionCode]       VARCHAR(40)    NOT NULL,
    [SortOrder]        INT            NOT NULL,
    [LabelEn]          NVARCHAR(200)  NOT NULL,
    [LabelFr]          NVARCHAR(200)  NOT NULL,
    CONSTRAINT [PK_ProfileOption] PRIMARY KEY CLUSTERED ([JurisdictionCode], [QuestionCode], [OptionCode]),
    CONSTRAINT [FK_ProfileOption_ProfileQuestion] FOREIGN KEY ([JurisdictionCode], [QuestionCode])
        REFERENCES [rules].[ProfileQuestion] ([JurisdictionCode], [QuestionCode])
);
