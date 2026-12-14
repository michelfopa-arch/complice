-- When the newest ticket read from the mailbox was received (roadmap #80): the support worker asks the mailbox for
-- messages from a little before it. NULL before the first one.
CREATE PROCEDURE [ops].[SupportTicket_LastReceived]
AS
BEGIN
    SET NOCOUNT ON;
    SELECT MAX([ReceivedUtc]) AS [ReceivedUtc] FROM [ops].[SupportTicket] WHERE [Source] = 'mail';
END;
