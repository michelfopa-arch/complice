-- Obligations for answers that are not saved, such as the free public quiz.
-- Result 1: obligations. Result 2: their sources.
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
END;
