-- The operator marks an error fixed (roadmap #19). If it happens again it reopens and is emailed again.
-- Returns 1 when the error was open.
CREATE PROCEDURE [ops].[Admin_ResolveError]
    @AppErrorId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [ops].[AppError] SET [ResolvedUtc] = SYSUTCDATETIME()
    WHERE [AppErrorId] = @AppErrorId AND ([ResolvedUtc] IS NULL OR [LastSeenUtc] > [ResolvedUtc]);

    SELECT CAST(@@ROWCOUNT AS BIT) AS [Resolved];
END;
