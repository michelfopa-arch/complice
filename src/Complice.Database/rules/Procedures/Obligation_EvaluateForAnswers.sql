-- Obligations for answers that are not saved, such as the free public quiz.
-- Result 1: obligations. Result 2: their sources. Result 3: why each one appears (roadmap #94): the answers that match
-- its conditions, with the question and answer texts. An obligation without a row may apply to every employer.
CREATE PROCEDURE [rules].[Obligation_EvaluateForAnswers]
    @JurisdictionCode CHAR(2),
    @AnswersJson      NVARCHAR(MAX),
    @AsOf             DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @AsOf = COALESCE(@AsOf, [rules].[fn_Today]());

    SELECT ob.[ObligationId], ob.[ObligationCode], ob.[Category], ob.[ReviewMonths], ob.[DueOn],
           ob.[TitleEn], ob.[TitleFr], ob.[SummaryEn], ob.[SummaryFr]
    FROM [rules].[fn_ObligationsForAnswers](@JurisdictionCode, @AsOf, @AnswersJson) f
    JOIN [rules].[Obligation] ob ON ob.[ObligationId] = f.[ObligationId]
    ORDER BY ob.[SortOrder];

    SELECT s.[ObligationId], s.[SortOrder], s.[TitleEn], s.[TitleFr], s.[UrlEn], s.[UrlFr]
    FROM [rules].[fn_ObligationsForAnswers](@JurisdictionCode, @AsOf, @AnswersJson) f
    JOIN [rules].[ObligationSource] s ON s.[ObligationId] = f.[ObligationId]
    ORDER BY s.[ObligationId], s.[SortOrder];

    SELECT c.[ObligationId], c.[QuestionCode], q.[SortOrder] AS [QuestionOrder], q.[TextEn] AS [QuestionEn], q.[TextFr] AS [QuestionFr],
           c.[OptionCode], o.[SortOrder] AS [OptionOrder], o.[LabelEn] AS [OptionEn], o.[LabelFr] AS [OptionFr]
    FROM [rules].[fn_ObligationsForAnswers](@JurisdictionCode, @AsOf, @AnswersJson) f
    JOIN [rules].[ObligationCondition] c ON c.[ObligationId] = f.[ObligationId]
    JOIN OPENJSON(@AnswersJson) WITH ([q] VARCHAR(40) '$.q', [o] VARCHAR(40) '$.o') a
        ON a.[q] = c.[QuestionCode] AND a.[o] = c.[OptionCode]
    JOIN [rules].[ProfileQuestion] q ON q.[JurisdictionCode] = c.[JurisdictionCode] AND q.[QuestionCode] = c.[QuestionCode]
    JOIN [rules].[ProfileOption] o
        ON o.[JurisdictionCode] = c.[JurisdictionCode] AND o.[QuestionCode] = c.[QuestionCode] AND o.[OptionCode] = c.[OptionCode]
    ORDER BY c.[ObligationId], q.[SortOrder];
END;
