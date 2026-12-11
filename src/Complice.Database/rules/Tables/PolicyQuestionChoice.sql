-- The answers offered for a quiz question. Exactly one is correct (checked by the seed script).
CREATE TABLE [rules].[PolicyQuestionChoice]
(
    [JurisdictionCode] CHAR(2)        NOT NULL,
    [TemplateCode]     VARCHAR(60)    NOT NULL,
    [QuestionCode]     VARCHAR(40)    NOT NULL,
    [ChoiceCode]       CHAR(1)        NOT NULL,
    [TextEn]           NVARCHAR(300)  NOT NULL,
    [TextFr]           NVARCHAR(300)  NOT NULL,
    [IsCorrect]        BIT            NOT NULL,
    CONSTRAINT [PK_PolicyQuestionChoice] PRIMARY KEY CLUSTERED ([JurisdictionCode], [TemplateCode], [QuestionCode], [ChoiceCode]),
    CONSTRAINT [FK_PolicyQuestionChoice_Question] FOREIGN KEY ([JurisdictionCode], [TemplateCode], [QuestionCode])
        REFERENCES [rules].[PolicyQuestion] ([JurisdictionCode], [TemplateCode], [QuestionCode]) ON DELETE CASCADE
);
