-- The admin page's error list (roadmap #19): open errors first, then the latest fixed ones.
-- @Reference: only the errors with that reference code (roadmap #43), as a person quoted it.
CREATE PROCEDURE [ops].[Admin_Errors]
    @Top INT = 50,
    @Reference CHAR(8) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@Top) [AppErrorId], [Source], [ExceptionType], [Message], [Detail], [RequestPath], [Reference], [Count],
           [FirstSeenUtc], [LastSeenUtc], [ResolvedUtc],
           CAST(CASE WHEN [ResolvedUtc] IS NULL OR [LastSeenUtc] > [ResolvedUtc] THEN 1 ELSE 0 END AS BIT) AS [IsOpen]
    FROM [ops].[AppError]
    WHERE @Reference IS NULL OR [Reference] = @Reference
    ORDER BY CASE WHEN [ResolvedUtc] IS NULL OR [LastSeenUtc] > [ResolvedUtc] THEN 0 ELSE 1 END, [LastSeenUtc] DESC;
END;
