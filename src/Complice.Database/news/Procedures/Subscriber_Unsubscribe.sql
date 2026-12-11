-- Stops the newsletter for the address the token belongs to, right away (CASL asks for 10 business days at most),
-- and drops its newsletter emails still waiting in the outbox. Repeating it changes nothing.
-- Returns one row, Outcome: 'unsubscribed' or 'invalid'.
CREATE PROCEDURE [news].[Subscriber_Unsubscribe]
    @UnsubscribeToken VARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Email NVARCHAR(256);
    SELECT @Email = [Email] FROM [news].[Subscriber] WHERE [UnsubscribeToken] = @UnsubscribeToken;

    IF @Email IS NULL
    BEGIN
        SELECT 'invalid' AS [Outcome];
        RETURN;
    END;

    BEGIN TRANSACTION;

    UPDATE [news].[Subscriber]
    SET [Status] = 'U', [UnsubscribedUtc] = SYSUTCDATETIME(), [ConfirmTokenHash] = NULL
    WHERE [UnsubscribeToken] = @UnsubscribeToken AND [Status] <> 'U';

    DELETE FROM [ops].[EmailOutbox]
    WHERE [ToAddress] = @Email AND [Status] = 'P' AND [ListUnsubscribeUrl] LIKE N'%' + @UnsubscribeToken;

    COMMIT TRANSACTION;
    SELECT 'unsubscribed' AS [Outcome];
END;
