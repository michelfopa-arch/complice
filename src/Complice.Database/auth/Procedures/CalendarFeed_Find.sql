-- Looks up a calendar feed by the hash of its token, before the business is known, and notes when it was read.
-- No row when the token does not exist (or was replaced).
CREATE PROCEDURE [auth].[CalendarFeed_Find]
    @TokenHash BINARY(32)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [auth].[CalendarFeed]
    SET [LastReadUtc] = SYSUTCDATETIME()
    OUTPUT inserted.[TenantId]
    WHERE [TokenHash] = @TokenHash;
END;
