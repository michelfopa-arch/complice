-- Counts a failed attempt to draft a ticket's reply (roadmap #80); after 3 the ticket waits for a person.
CREATE PROCEDURE [ops].[SupportTicket_DraftFailed]
    @SupportTicketId INT,
    @Error           NVARCHAR(400)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [ops].[SupportTicket]
    SET [DraftAttempts] = CASE WHEN [DraftAttempts] < 255 THEN [DraftAttempts] + 1 ELSE 255 END, [DraftError] = LEFT(@Error, 400)
    WHERE [SupportTicketId] = @SupportTicketId;
END;
