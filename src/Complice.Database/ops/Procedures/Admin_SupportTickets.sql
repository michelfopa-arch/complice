-- Support tickets for the admin page (roadmap #80), newest first, optionally of one status or category.
-- Operator only: the page checks Operator:Emails first. The email body is not listed.
CREATE PROCEDURE [ops].[Admin_SupportTickets]
    @Status   VARCHAR(10) = NULL,
    @Category VARCHAR(10) = NULL,
    @Top      INT = 100
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@Top) t.[SupportTicketId], t.[Source], t.[ReceivedUtc], t.[FromAddress], t.[FromName], t.[ToAddress], t.[Subject],
           t.[UserId], t.[TenantId], t.[JurisdictionCode], t.[Culture], t.[Category], t.[IsUrgent], t.[AckOnly], t.[Status],
           t.[StatusUtc], t.[WebLink], t.[ContactMessageId], t.[PilotApplicationId], t.[Excerpt], t.[DraftKind], t.[DraftWebLink],
           t.[DraftedUtc], t.[DraftAttempts], t.[DraftError]
    FROM [ops].[SupportTicket] t
    WHERE (@Status IS NULL OR t.[Status] = @Status) AND (@Category IS NULL OR t.[Category] = @Category)
    ORDER BY t.[ReceivedUtc] DESC, t.[SupportTicketId] DESC;
END;
