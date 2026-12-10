-- When an obligation applies. Each row allows one answer to one setup question.
-- The obligation applies when, for every question it names, the business's answer is one of the allowed options.
-- An obligation with no conditions applies to every business of the jurisdiction.
-- Example: headcount ∈ {n25_49, n50_99, n100_plus} means "25 employees or more".
CREATE TABLE [rules].[ObligationCondition]
(
    [ObligationId]     INT          NOT NULL,
    [JurisdictionCode] CHAR(2)      NOT NULL,
    [QuestionCode]     VARCHAR(40)  NOT NULL,
    [OptionCode]       VARCHAR(40)  NOT NULL,
    CONSTRAINT [PK_ObligationCondition] PRIMARY KEY CLUSTERED ([ObligationId], [QuestionCode], [OptionCode]),
    CONSTRAINT [FK_ObligationCondition_Obligation] FOREIGN KEY ([ObligationId]) REFERENCES [rules].[Obligation] ([ObligationId]),
    CONSTRAINT [FK_ObligationCondition_ProfileOption] FOREIGN KEY ([JurisdictionCode], [QuestionCode], [OptionCode])
        REFERENCES [rules].[ProfileOption] ([JurisdictionCode], [QuestionCode], [OptionCode])
);
