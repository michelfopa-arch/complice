-- Lists the setup questions of an active jurisdiction, in order.
-- Result 1: questions. Result 2: their options. An inactive jurisdiction returns no questions.
CREATE PROCEDURE [rules].[ProfileQuestion_List]
    @JurisdictionCode CHAR(2)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT q.[QuestionCode], q.[SortOrder], q.[TextEn], q.[TextFr], q.[HintEn], q.[HintFr], q.[WhyEn], q.[WhyFr]
    FROM [rules].[ProfileQuestion] q
    JOIN [rules].[Jurisdiction] j ON j.[JurisdictionCode] = q.[JurisdictionCode]
    WHERE q.[JurisdictionCode] = @JurisdictionCode AND q.[IsActive] = 1 AND j.[IsActive] = 1
    ORDER BY q.[SortOrder];

    SELECT o.[QuestionCode], o.[OptionCode], o.[SortOrder], o.[LabelEn], o.[LabelFr]
    FROM [rules].[ProfileOption] o
    JOIN [rules].[ProfileQuestion] q ON q.[JurisdictionCode] = o.[JurisdictionCode] AND q.[QuestionCode] = o.[QuestionCode]
    JOIN [rules].[Jurisdiction] j ON j.[JurisdictionCode] = q.[JurisdictionCode]
    WHERE o.[JurisdictionCode] = @JurisdictionCode AND q.[IsActive] = 1 AND j.[IsActive] = 1
    ORDER BY q.[SortOrder], o.[SortOrder];
END;
