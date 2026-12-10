-- Creates the business's calendar feed address, or replaces it (the old address stops working at once).
-- The user must belong to the business.
CREATE PROCEDURE [auth].[CalendarFeed_Set]
    @TenantId  INT,
    @UserId    INT,
    @TokenHash BINARY(32)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WHERE [UserId] = @UserId AND [TenantId] = @TenantId)
        THROW 50070, 'The user does not belong to this business.', 1;

    MERGE [auth].[CalendarFeed] WITH (HOLDLOCK) AS [target]
    USING (SELECT @TenantId AS [TenantId]) AS [source]
    ON [target].[TenantId] = [source].[TenantId]
    WHEN MATCHED THEN
        UPDATE SET [TokenHash] = @TokenHash, [CreatedUtc] = SYSUTCDATETIME(), [CreatedByUserId] = @UserId, [LastReadUtc] = NULL
    WHEN NOT MATCHED THEN
        INSERT ([TenantId], [TokenHash], [CreatedByUserId]) VALUES (@TenantId, @TokenHash, @UserId);
END;
