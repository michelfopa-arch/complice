-- The business's complaint cases, open ones first, newest first (roadmap #25). Only for the owner: returns nothing
-- to anyone else, so a manager cannot learn that a complaint exists.
CREATE PROCEDURE [tenant].[ComplaintCase_List]
    @TenantId    INT,
    @ActorUserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT c.[ComplaintCaseId], c.[Reference], c.[ReceivedOn], c.[InvestigatorKind],
           c.[InvestigationStartedOn], c.[InvestigationEndedOn], c.[ResultsSentOn]
    FROM [tenant].[ComplaintCase] c
    WHERE c.[TenantId] = @TenantId
      AND EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId AND [Role] = 'owner')
    ORDER BY CASE WHEN c.[ResultsSentOn] IS NULL THEN 0 ELSE 1 END, c.[ReceivedOn] DESC, c.[ComplaintCaseId] DESC;
END;
