-- Every obligation of a jurisdiction for the public pages, one row per obligation: the version in force on @AsOf,
-- or the first future version when none is in force yet (a law that starts later). NextVersionFrom tells the page
-- that the rule changes on that day.
-- Result 1: obligations. Result 2: sources. Result 3: conditions with question and option texts. Result 4: templates.
CREATE PROCEDURE [rules].[Obligation_ListPublic]
    @JurisdictionCode CHAR(2),
    @AsOf             DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @AsOf = COALESCE(@AsOf, [rules].[fn_Today]());

    DECLARE @Shown TABLE ([ObligationId] INT PRIMARY KEY, [NextVersionFrom] DATE NULL);

    WITH [Version] AS
    (
        SELECT ob.[ObligationId], ob.[ObligationCode], ob.[EffectiveFrom],
               ROW_NUMBER() OVER (PARTITION BY ob.[ObligationCode] ORDER BY ob.[EffectiveFrom]) AS [Rank]
        FROM [rules].[Obligation] ob
        WHERE ob.[JurisdictionCode] = @JurisdictionCode
          AND (ob.[EffectiveTo] IS NULL OR ob.[EffectiveTo] > @AsOf)
    )
    INSERT INTO @Shown ([ObligationId], [NextVersionFrom])
    SELECT v.[ObligationId],
           (SELECT MIN(n.[EffectiveFrom]) FROM [rules].[Obligation] n
            WHERE n.[JurisdictionCode] = @JurisdictionCode AND n.[ObligationCode] = v.[ObligationCode]
              AND n.[EffectiveFrom] > v.[EffectiveFrom])
    FROM [Version] v
    WHERE v.[Rank] = 1;

    SELECT ob.[ObligationId], ob.[ObligationCode], ob.[Category], ob.[SortOrder], ob.[ReviewMonths],
           ob.[EffectiveFrom], s.[NextVersionFrom],
           ob.[TitleEn], ob.[TitleFr], ob.[SummaryEn], ob.[SummaryFr]
    FROM @Shown s
    JOIN [rules].[Obligation] ob ON ob.[ObligationId] = s.[ObligationId]
    ORDER BY ob.[SortOrder];

    SELECT src.[ObligationId], src.[SortOrder], src.[TitleEn], src.[TitleFr], src.[UrlEn], src.[UrlFr]
    FROM @Shown s
    JOIN [rules].[ObligationSource] src ON src.[ObligationId] = s.[ObligationId]
    ORDER BY src.[ObligationId], src.[SortOrder];

    SELECT c.[ObligationId], c.[QuestionCode], q.[SortOrder] AS [QuestionOrder], q.[TextEn] AS [QuestionEn], q.[TextFr] AS [QuestionFr],
           c.[OptionCode], o.[SortOrder] AS [OptionOrder], o.[LabelEn] AS [OptionEn], o.[LabelFr] AS [OptionFr]
    FROM @Shown s
    JOIN [rules].[ObligationCondition] c ON c.[ObligationId] = s.[ObligationId]
    JOIN [rules].[ProfileQuestion] q ON q.[JurisdictionCode] = c.[JurisdictionCode] AND q.[QuestionCode] = c.[QuestionCode]
    JOIN [rules].[ProfileOption] o ON o.[JurisdictionCode] = c.[JurisdictionCode] AND o.[QuestionCode] = c.[QuestionCode] AND o.[OptionCode] = c.[OptionCode]
    ORDER BY c.[ObligationId], q.[SortOrder], o.[SortOrder];

    SELECT t.[ObligationCode], t.[TemplateCode], t.[TitleEn], t.[TitleFr]
    FROM [rules].[Template] t
    WHERE t.[JurisdictionCode] = @JurisdictionCode
    ORDER BY t.[SortOrder];
END;
