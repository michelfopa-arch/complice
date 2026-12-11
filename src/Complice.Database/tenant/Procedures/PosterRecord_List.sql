-- Everything the business recorded about its posters, newest first, with who recorded it.
CREATE PROCEDURE [tenant].[PosterRecord_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.[PosterRecordId], r.[PosterCode], r.[IsPosted], r.[PostedOn], r.[Location], r.[FileName],
           r.[RecordedUtc], u.[Email] AS [RecordedBy]
    FROM [tenant].[PosterRecord] r
    JOIN [auth].[AppUser] u ON u.[UserId] = r.[RecordedByUserId]
    WHERE r.[TenantId] = @TenantId
    ORDER BY r.[PosterRecordId] DESC;
END;
