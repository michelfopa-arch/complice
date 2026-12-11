-- Saves a suggested question. A site-wide cap per hour stops a flood from many addresses
-- (the web app also limits each IP address).
-- Returns one row, Outcome: 'saved' or 'busy' (cap reached: nothing saved).
CREATE PROCEDURE [ops].[QuestionSuggestion_Create]
    @JurisdictionCode CHAR(2),
    @Culture          CHAR(2),
    @Question         NVARCHAR(1000),
    @PagePath         NVARCHAR(200) = NULL,
    @MaxPerHour       INT = 200
AS
BEGIN
    SET NOCOUNT ON;

    IF (SELECT COUNT(*) FROM [ops].[QuestionSuggestion] WHERE [CreatedUtc] > DATEADD(HOUR, -1, SYSUTCDATETIME())) >= @MaxPerHour
    BEGIN
        SELECT 'busy' AS [Outcome];
        RETURN;
    END;

    INSERT INTO [ops].[QuestionSuggestion] ([JurisdictionCode], [Culture], [Question], [PagePath])
    VALUES (@JurisdictionCode, @Culture, @Question, @PagePath);

    SELECT 'saved' AS [Outcome];
END;
