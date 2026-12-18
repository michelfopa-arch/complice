-- The seconds left of the update notice (roadmap #115), or 0 when there is none or it has expired. Seconds and not a
-- time, so the web app never compares its own clock with the database's.
CREATE PROCEDURE [ops].[DeployNotice_Get]
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now DATETIME2(3) = SYSUTCDATETIME();

    SELECT ISNULL(MAX(DATEDIFF(SECOND, @Now, [ExpiresUtc])), 0) AS [SecondsLeft]
    FROM [ops].[DeployNotice]
    WHERE [ExpiresUtc] > @Now;
END;
