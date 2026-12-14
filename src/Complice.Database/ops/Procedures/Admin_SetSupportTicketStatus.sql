-- The operator marks a support ticket answered (replied some other way) or closed (spam, nothing to do), or opens it
-- again (roadmap #80). Returns 1 when the status changed.
CREATE PROCEDURE [ops].[Admin_SetSupportTicketStatus]
    @SupportTicketId INT,
    @Status          VARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [ops].[SupportTicket]
    SET [Status] = CASE WHEN @Status = 'new' AND [DraftMessageId] IS NOT NULL THEN 'drafted' ELSE @Status END,
        [StatusUtc] = SYSUTCDATETIME()
    WHERE [SupportTicketId] = @SupportTicketId AND @Status IN ('new', 'answered', 'closed')
      AND [Status] <> CASE WHEN @Status = 'new' AND [DraftMessageId] IS NOT NULL THEN 'drafted' ELSE @Status END;

    SELECT CAST(@@ROWCOUNT AS BIT) AS [Changed];
END;
