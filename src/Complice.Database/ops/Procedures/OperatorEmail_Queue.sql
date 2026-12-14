-- Queues one email to each operator address (the notice sent at each operator sign-in). @ToJson: ["a@example.com", ...].
CREATE PROCEDURE [ops].[OperatorEmail_Queue]
    @ToJson   NVARCHAR(MAX),
    @Subject  NVARCHAR(400),
    @TextBody NVARCHAR(MAX),
    @HtmlBody NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody])
    SELECT DISTINCT LEFT(LTRIM(RTRIM([value])), 256), @Subject, @HtmlBody, @TextBody
    FROM OPENJSON(@ToJson)
    WHERE [type] = 1 AND LTRIM(RTRIM([value])) LIKE N'%_@_%';

    SELECT @@ROWCOUNT AS [Queued];
END;
