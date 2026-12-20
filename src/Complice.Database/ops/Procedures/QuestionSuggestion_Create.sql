-- Saves a suggested question. A site-wide cap per hour stops a flood from many addresses
-- (the web app also limits each IP address).
-- When @NotifyTo is given, queues a notice to the support address, for the first @MaxNoticesPerHour questions of the hour
-- only: past that, questions are still saved and wait on the admin page.
-- Returns one row, Outcome: 'saved' or 'busy' (cap reached: nothing saved).
CREATE PROCEDURE [ops].[QuestionSuggestion_Create]
    @JurisdictionCode CHAR(2),
    @Culture          CHAR(2),
    @Question         NVARCHAR(1000),
    @PagePath         NVARCHAR(200) = NULL,
    @MaxPerHour       INT = 200,
    @NotifyTo         NVARCHAR(256) = NULL,
    @Subject          NVARCHAR(400) = NULL,
    @HtmlBody         NVARCHAR(MAX) = NULL,
    @TextBody         NVARCHAR(MAX) = NULL,
    @MaxNoticesPerHour INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @LastHour INT = (SELECT COUNT(*) FROM [ops].[QuestionSuggestion] WHERE [CreatedUtc] > DATEADD(HOUR, -1, SYSUTCDATETIME()));

    IF @LastHour >= @MaxPerHour
    BEGIN
        SELECT 'busy' AS [Outcome];
        RETURN;
    END;

    BEGIN TRANSACTION;

    INSERT INTO [ops].[QuestionSuggestion] ([JurisdictionCode], [Culture], [Question], [PagePath])
    VALUES (@JurisdictionCode, @Culture, @Question, @PagePath);

    IF @NotifyTo IS NOT NULL AND @LastHour < @MaxNoticesPerHour
        INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [JurisdictionCode])
        VALUES (@NotifyTo, @Subject, @HtmlBody, @TextBody, @JurisdictionCode);

    COMMIT TRANSACTION;

    SELECT 'saved' AS [Outcome];
END;
