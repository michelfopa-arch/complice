-- Marks a suggested question published as a page (P, with its address), dismissed (D) or new again (N).
-- Returns 1 when changed.
CREATE PROCEDURE [ops].[Admin_SetSuggestionStatus]
    @QuestionSuggestionId INT,
    @Status               CHAR(1),
    @PublishedPath        NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [ops].[QuestionSuggestion]
    SET [Status] = @Status, [PublishedPath] = CASE WHEN @Status = 'P' THEN @PublishedPath END
    WHERE [QuestionSuggestionId] = @QuestionSuggestionId;
    SELECT CAST(@@ROWCOUNT AS BIT) AS [Changed];
END;
