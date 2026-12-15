-- The history of one obligation for a business, newest first, across all versions of the rule.
CREATE PROCEDURE [tenant].[ObligationEvidence_List]
    @TenantId       INT,
    @ObligationCode VARCHAR(60)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT ev.[EvidenceId], ev.[IsDone], ev.[CompletedOn], ev.[Note], ev.[RecordedUtc],
           COALESCE(u.[DisplayName], u.[Email]) AS [RecordedBy], version.[EffectiveFrom] AS [RuleVersionFrom],
           u.[DisplayName] AS [RecordedByName]   -- QT-14: the page shows a name, never the sign-in email
    FROM [tenant].[ObligationEvidence] ev
    JOIN [rules].[Obligation] version ON version.[ObligationId] = ev.[ObligationId]
    JOIN [tenant].[Tenant] t ON t.[TenantId] = ev.[TenantId] AND t.[JurisdictionCode] = version.[JurisdictionCode]
    JOIN [auth].[AppUser] u ON u.[UserId] = ev.[RecordedByUserId]
    WHERE ev.[TenantId] = @TenantId AND version.[ObligationCode] = @ObligationCode
    ORDER BY ev.[EvidenceId] DESC;
END;
