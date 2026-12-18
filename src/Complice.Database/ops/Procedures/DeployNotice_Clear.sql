-- Ends the update notice (roadmap #115). The web app calls it once healthy, with how long it has been running: only an
-- app started after the notice was raised (the new one, or the previous package after a rollback) ends it, never the
-- old app still running while its replacement is being installed. Without @RunningSeconds the notice ends at once.
CREATE PROCEDURE [ops].[DeployNotice_Clear]
    @RunningSeconds INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM [ops].[DeployNotice]
    WHERE @RunningSeconds IS NULL
       OR [StartedUtc] <= DATEADD(SECOND, -@RunningSeconds, SYSUTCDATETIME());

    SELECT @@ROWCOUNT AS [Cleared];
END;
