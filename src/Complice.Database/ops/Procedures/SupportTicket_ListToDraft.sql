-- New tickets that still need a reply draft (roadmap #80), oldest first, with the text to answer: the email's body,
-- or the contact message or pilot application it points to. A ticket is tried at most 3 times.
-- @WithAnswers = 0 (no AI set up): only the tickets that get an acknowledgement, which needs no AI.
CREATE PROCEDURE [ops].[SupportTicket_ListToDraft]
    @Top         INT = 10,
    @WithAnswers BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@Top) t.[SupportTicketId], t.[Source], t.[ReceivedUtc], t.[FromAddress], t.[FromName], t.[ToAddress], t.[Subject],
           t.[UserId], t.[TenantId], t.[JurisdictionCode], t.[Culture], t.[Category], t.[IsUrgent], t.[AckOnly],
           t.[GraphMessageId], t.[ConversationId],
           COALESCE(t.[Body], c.[Message], p.[Hope], t.[Excerpt]) AS [Body], p.[BusinessName]
    FROM [ops].[SupportTicket] t
    LEFT JOIN [ops].[ContactMessage] c ON c.[ContactMessageId] = t.[ContactMessageId]
    LEFT JOIN [ops].[PilotApplication] p ON p.[PilotApplicationId] = t.[PilotApplicationId]
    WHERE t.[Status] = 'new' AND t.[DraftMessageId] IS NULL AND t.[DraftAttempts] < 3
      AND (@WithAnswers = 1 OR t.[AckOnly] = 1)
    ORDER BY t.[ReceivedUtc], t.[SupportTicketId];
END;
