-- Queues the alert email about the errors listed by ops.AppError_ListToAlert, to each operator, and marks those
-- errors alerted, in one transaction. @ToJson: ["a@example.com", ...]; @IdsJson: [12, 15].
CREATE PROCEDURE [ops].[AppError_QueueAlert]
    @ToJson   NVARCHAR(MAX),
    @IdsJson  NVARCHAR(MAX),
    @Subject  NVARCHAR(400),
    @TextBody NVARCHAR(MAX),
    @HtmlBody NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody])
    SELECT DISTINCT LEFT(LTRIM(RTRIM([value])), 256), @Subject, @HtmlBody, @TextBody
    FROM OPENJSON(@ToJson)
    WHERE [type] = 1 AND LTRIM(RTRIM([value])) LIKE N'%_@_%';

    DECLARE @Queued INT = @@ROWCOUNT;

    UPDATE [ops].[AppError] SET [AlertedUtc] = SYSUTCDATETIME()
    WHERE [AppErrorId] IN (SELECT CAST([value] AS INT) FROM OPENJSON(@IdsJson) WHERE [type] = 2);

    COMMIT TRANSACTION;
    SELECT @Queued AS [Queued];
END;
