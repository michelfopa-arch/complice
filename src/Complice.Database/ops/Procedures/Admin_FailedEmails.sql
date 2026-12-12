-- Emails given up after their retries, newest first (roadmap #17). CanRetry: the body is still there
-- (a sensitive email that was given up has lost it: the person must ask again, for example for a new sign-in code).
CREATE PROCEDURE [ops].[Admin_FailedEmails]
    @Top INT = 50
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@Top) [EmailOutboxId], [ToAddress], [Subject], [CreatedUtc], CAST([FailedAttempts] AS INT) AS [FailedAttempts], [LastError],
           CAST(CASE WHEN [HtmlBody] IS NOT NULL OR [TextBody] IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS [CanRetry]
    FROM [ops].[EmailOutbox]
    WHERE [Status] = 'F'
    ORDER BY [CreatedUtc] DESC, [EmailOutboxId] DESC;
END;
