-- Errors to email the operator about (roadmap #19): seen since the last alert and open (never marked fixed, or seen
-- again after). At most one alert per kind of error per @QuietMinutes, so a broken page sends one email, not hundreds.
CREATE PROCEDURE [ops].[AppError_ListToAlert]
    @QuietMinutes INT = 60
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    SELECT TOP (20) [AppErrorId], [Source], [ExceptionType], [Message], [RequestPath], [Count], [FirstSeenUtc], [LastSeenUtc],
           CAST(CASE WHEN [AlertedUtc] IS NULL THEN 1 ELSE 0 END AS BIT) AS [IsNew]
    FROM [ops].[AppError]
    WHERE ([ResolvedUtc] IS NULL OR [LastSeenUtc] > [ResolvedUtc])
      AND ([AlertedUtc] IS NULL OR ([LastSeenUtc] > [AlertedUtc] AND [AlertedUtc] < DATEADD(MINUTE, -@QuietMinutes, @Now)))
    ORDER BY [LastSeenUtc] DESC;
END;
