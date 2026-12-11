-- A short question an employee answers before signing a policy, to show they understood it (the quiz).
-- Questions belong to a template, not to one version: they ask about what every version says.
-- ExplanationEn/Fr points back to the part of the policy that answers it, shown after a wrong answer.
CREATE TABLE [rules].[PolicyQuestion]
(
    [JurisdictionCode] CHAR(2)        NOT NULL,
    [TemplateCode]     VARCHAR(60)    NOT NULL,
    [QuestionCode]     VARCHAR(40)    NOT NULL,
    [SortOrder]        INT            NOT NULL,
    [PromptEn]         NVARCHAR(400)  NOT NULL,
    [PromptFr]         NVARCHAR(400)  NOT NULL,
    [ExplanationEn]    NVARCHAR(400)  NOT NULL,
    [ExplanationFr]    NVARCHAR(400)  NOT NULL,
    CONSTRAINT [PK_PolicyQuestion] PRIMARY KEY CLUSTERED ([JurisdictionCode], [TemplateCode], [QuestionCode]),
    CONSTRAINT [FK_PolicyQuestion_Template] FOREIGN KEY ([JurisdictionCode], [TemplateCode]) REFERENCES [rules].[Template] ([JurisdictionCode], [TemplateCode])
);
