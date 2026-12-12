-- Suggested questions for the admin page: new ones first, then the latest (roadmap #17).
CREATE PROCEDURE [ops].[Admin_Suggestions]
    @Top INT = 50
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@Top) [QuestionSuggestionId], [JurisdictionCode], [Culture], [Question], [PagePath], [Status], [PublishedPath], [CreatedUtc]
    FROM [ops].[QuestionSuggestion]
    ORDER BY CASE WHEN [Status] = 'N' THEN 0 ELSE 1 END, [CreatedUtc] DESC, [QuestionSuggestionId] DESC;
END;
