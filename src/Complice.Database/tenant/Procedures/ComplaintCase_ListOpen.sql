-- Open complaint cases (results not sent yet), for the owner's weekly reminder (roadmap #25). The reminder service
-- shows them to the owner only.
CREATE PROCEDURE [tenant].[ComplaintCase_ListOpen]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT [ComplaintCaseId], [Reference], [ReceivedOn], [InvestigatorKind],
           [InvestigationStartedOn], [InvestigationEndedOn], [ResultsSentOn]
    FROM [tenant].[ComplaintCase]
    WHERE [TenantId] = @TenantId AND [ResultsSentOn] IS NULL
    ORDER BY [ReceivedOn];
END;
