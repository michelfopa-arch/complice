-- Pilot programme applications for the admin page (roadmap #58), newest first. Read-only: the operator replies by email.
CREATE PROCEDURE [ops].[Admin_PilotApplications]
    @Top INT = 50
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@Top) [PilotApplicationId], [JurisdictionCode], [Culture], [BusinessName], [ContactName], [Email],
           [EmployeeBand], [Sector], [Hope], [ConsentText], [Source], [CreatedUtc]
    FROM [ops].[PilotApplication]
    ORDER BY [CreatedUtc] DESC, [PilotApplicationId] DESC;
END;
