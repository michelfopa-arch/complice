-- Marks as answered the open tickets of the conversations where the mailbox sent a reply (roadmap #80).
-- @SentJson: [{"c": conversation id, "s": when the reply was sent (UTC)}]. A reply sent before the ticket's message
-- arrived does not answer it. Returns the number of tickets marked.
CREATE PROCEDURE [ops].[SupportTicket_MarkAnswered]
    @SentJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE t
    SET t.[Status] = 'answered', t.[StatusUtc] = SYSUTCDATETIME()
    FROM [ops].[SupportTicket] t
    WHERE t.[Status] IN ('new', 'drafted') AND t.[ConversationId] IS NOT NULL
      AND EXISTS (SELECT 1 FROM OPENJSON(@SentJson) WITH ([c] NVARCHAR(400), [s] DATETIME2(0)) j
                  WHERE j.[c] = t.[ConversationId] AND j.[s] >= t.[ReceivedUtc]);

    SELECT @@ROWCOUNT AS [Answered];
END;
