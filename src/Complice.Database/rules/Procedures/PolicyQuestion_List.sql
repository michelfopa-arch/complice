-- The quiz of a template: one row per answer offered, questions in order. No rows: the policy has no quiz.
-- IsCorrect is returned for the signing page's feedback; the signing procedure checks the answers again.
CREATE PROCEDURE [rules].[PolicyQuestion_List]
    @JurisdictionCode CHAR(2),
    @TemplateCode     VARCHAR(60)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT q.[QuestionCode], q.[PromptEn], q.[PromptFr], q.[ExplanationEn], q.[ExplanationFr],
           c.[ChoiceCode], c.[TextEn], c.[TextFr], c.[IsCorrect]
    FROM [rules].[PolicyQuestion] q
    JOIN [rules].[PolicyQuestionChoice] c
      ON c.[JurisdictionCode] = q.[JurisdictionCode] AND c.[TemplateCode] = q.[TemplateCode] AND c.[QuestionCode] = q.[QuestionCode]
    WHERE q.[JurisdictionCode] = @JurisdictionCode AND q.[TemplateCode] = @TemplateCode
    ORDER BY q.[SortOrder], c.[ChoiceCode];
END;
