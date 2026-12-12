-- Sends a given-up email again, from the admin page (roadmap #17). Returns 1 when it was put back in the queue.
CREATE PROCEDURE [ops].[Admin_RetryEmail]
    @EmailOutboxId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [ops].[EmailOutbox]
    SET [Status] = 'P', [FailedAttempts] = 0, [NextAttemptUtc] = SYSUTCDATETIME(), [ClaimedUtc] = NULL
    WHERE [EmailOutboxId] = @EmailOutboxId AND [Status] = 'F' AND ([HtmlBody] IS NOT NULL OR [TextBody] IS NOT NULL);

    SELECT CAST(@@ROWCOUNT AS BIT) AS [Retried];
END;
