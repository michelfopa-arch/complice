-- Whether a business has a calendar feed address, since when, and when a calendar app last read it.
-- No row when it has none.
CREATE PROCEDURE [auth].[CalendarFeed_Get]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [CreatedUtc], [LastReadUtc]
    FROM [auth].[CalendarFeed]
    WHERE [TenantId] = @TenantId;
END;
