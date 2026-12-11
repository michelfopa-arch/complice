-- The person clicked the confirmation link and pressed the button: the subscription starts.
-- @UnsubscribeToken comes from the web app (random, URL-safe); every newsletter email carries it.
-- Returns one row, Outcome: 'confirmed', 'already' (confirmed before), 'expired' or 'invalid'.
CREATE PROCEDURE [news].[Subscriber_Confirm]
    @ConfirmTokenHash BINARY(32),
    @UnsubscribeToken VARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @Id INT, @Status CHAR(1), @Expires DATETIME2(0);

    SELECT @Id = [SubscriberId], @Status = [Status], @Expires = [ConfirmExpiresUtc]
    FROM [news].[Subscriber]
    WHERE [ConfirmTokenHash] = @ConfirmTokenHash;

    IF @Id IS NULL OR @Status = 'U'
    BEGIN
        SELECT 'invalid' AS [Outcome];
        RETURN;
    END;
    IF @Status = 'C'
    BEGIN
        SELECT 'already' AS [Outcome];
        RETURN;
    END;
    IF @Expires <= @Now
    BEGIN
        SELECT 'expired' AS [Outcome];
        RETURN;
    END;

    UPDATE [news].[Subscriber]
    SET [Status] = 'C', [ConfirmedUtc] = @Now, [UnsubscribedUtc] = NULL, [ConfirmationsSent] = 0,
        [UnsubscribeToken] = @UnsubscribeToken
    WHERE [SubscriberId] = @Id AND [Status] = 'P';

    SELECT 'confirmed' AS [Outcome];
END;
