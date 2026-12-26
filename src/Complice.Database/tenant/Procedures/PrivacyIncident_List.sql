-- The business's confidentiality incident register, newest first (roadmap #32). Only for the owner: returns nothing
-- to anyone else.
CREATE PROCEDURE [tenant].[PrivacyIncident_List]
    @TenantId    INT,
    @ActorUserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT i.[PrivacyIncidentId], i.[Reference], i.[OccurredOn], i.[DiscoveredOn], i.[Circumstances], i.[InformationKinds],
           i.[PeopleCount], i.[SeriousRisk], i.[CaiNotifiedOn], i.[PeopleNotifiedOn], i.[Measures], i.[UpdatedUtc],
           i.[RiskReasons], i.[PublicNotice]
    FROM [tenant].[PrivacyIncident] i
    WHERE i.[TenantId] = @TenantId
      AND EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId AND [Role] = 'owner')
    ORDER BY i.[DiscoveredOn] DESC, i.[PrivacyIncidentId] DESC;
END;
