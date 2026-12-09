-- Records a failed send. Retries later with a growing delay (2, 4, 8, 16 minutes),
-- then gives up after @MaxAttempts. A sensitive email that is given up has its body cleared.
CREATE PROCEDURE [ops].[EmailOutbox_MarkFailed]
    @EmailOutboxId INT,
    @Error         NVARCHAR(1000),
    @MaxAttempts   TINYINT = 5
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    UPDATE [ops].[EmailOutbox]
    SET [FailedAttempts] = [FailedAttempts] + 1,
        [LastError]      = @Error,
        [Status]         = CASE WHEN [FailedAttempts] + 1 >= @MaxAttempts THEN 'F' ELSE 'P' END,
        [NextAttemptUtc] = DATEADD(MINUTE, POWER(2, [FailedAttempts] + 1), @Now),
        [HtmlBody]       = CASE WHEN [IsSensitive] = 1 AND [FailedAttempts] + 1 >= @MaxAttempts THEN NULL ELSE [HtmlBody] END,
        [TextBody]       = CASE WHEN [IsSensitive] = 1 AND [FailedAttempts] + 1 >= @MaxAttempts THEN NULL ELSE [TextBody] END
    WHERE [EmailOutboxId] = @EmailOutboxId;
END;
