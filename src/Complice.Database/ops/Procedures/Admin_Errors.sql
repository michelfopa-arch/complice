-- The admin page's error list (roadmap #19): open errors first, then the latest fixed ones.
CREATE PROCEDURE [ops].[Admin_Errors]
    @Top INT = 50
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@Top) [AppErrorId], [Source], [ExceptionType], [Message], [Detail], [RequestPath], [Count],
           [FirstSeenUtc], [LastSeenUtc], [ResolvedUtc],
           CAST(CASE WHEN [ResolvedUtc] IS NULL OR [LastSeenUtc] > [ResolvedUtc] THEN 1 ELSE 0 END AS BIT) AS [IsOpen]
    FROM [ops].[AppError]
    ORDER BY CASE WHEN [ResolvedUtc] IS NULL OR [LastSeenUtc] > [ResolvedUtc] THEN 0 ELSE 1 END, [LastSeenUtc] DESC;
END;
