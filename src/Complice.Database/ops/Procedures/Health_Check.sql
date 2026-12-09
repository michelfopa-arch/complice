-- Used by the /health endpoint: proves the app can reach the database and run a procedure.
CREATE PROCEDURE [ops].[Health_Check]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        DB_NAME() AS [DatabaseName],
        (SELECT COUNT(*) FROM [rules].[Jurisdiction] WHERE [IsActive] = 1) AS [ActiveJurisdictionCount];
END;
