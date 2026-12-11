-- For the unsubscribe page: the address and whether it is still subscribed. No row when the token is unknown.
CREATE PROCEDURE [news].[Subscriber_GetByToken]
    @UnsubscribeToken VARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [Email], [JurisdictionCode], [Culture], CAST(CASE WHEN [Status] = 'C' THEN 1 ELSE 0 END AS BIT) AS [IsSubscribed]
    FROM [news].[Subscriber]
    WHERE [UnsubscribeToken] = @UnsubscribeToken;
END;
