-- The newsletter status of an address in a province, for the My account page (roadmap #14). No row: never asked.
CREATE PROCEDURE [news].[Subscriber_GetByEmail]
    @Email            NVARCHAR(256),
    @JurisdictionCode CHAR(2)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [Status], [UnsubscribeToken]
    FROM [news].[Subscriber]
    WHERE [Email] = @Email AND [JurisdictionCode] = @JurisdictionCode;
END;
