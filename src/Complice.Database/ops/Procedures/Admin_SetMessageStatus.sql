-- Marks a contact-form message answered (A), closed without answer (C) or new again (N). Returns 1 when changed.
CREATE PROCEDURE [ops].[Admin_SetMessageStatus]
    @ContactMessageId INT,
    @Status           CHAR(1)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [ops].[ContactMessage] SET [Status] = @Status WHERE [ContactMessageId] = @ContactMessageId AND [Status] <> @Status;
    SELECT CAST(@@ROWCOUNT AS BIT) AS [Changed];
END;
