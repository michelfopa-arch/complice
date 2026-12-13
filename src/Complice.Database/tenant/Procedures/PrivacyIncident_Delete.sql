-- The owner deletes an entry recorded by mistake (roadmap #32). Returns 1 when deleted. Errors: 50080 OWNER_REQUIRED.
CREATE PROCEDURE [tenant].[PrivacyIncident_Delete]
    @TenantId          INT,
    @ActorUserId       INT,
    @PrivacyIncidentId INT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId AND [Role] = 'owner')
        THROW 50080, N'OWNER_REQUIRED', 1;
    DELETE FROM [tenant].[PrivacyIncident] WHERE [PrivacyIncidentId] = @PrivacyIncidentId AND [TenantId] = @TenantId;
    SELECT CAST(@@ROWCOUNT AS BIT) AS [Deleted];
END;
