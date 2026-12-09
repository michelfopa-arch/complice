-- Marks an email as sent. Sensitive bodies (sign-in codes) are cleared.
CREATE PROCEDURE [ops].[EmailOutbox_MarkSent]
    @EmailOutboxId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [ops].[EmailOutbox]
    SET [Status]   = 'S',
        [SentUtc]  = SYSUTCDATETIME(),
        [HtmlBody] = CASE WHEN [IsSensitive] = 1 THEN NULL ELSE [HtmlBody] END,
        [TextBody] = CASE WHEN [IsSensitive] = 1 THEN NULL ELSE [TextBody] END
    WHERE [EmailOutboxId] = @EmailOutboxId;
END;
