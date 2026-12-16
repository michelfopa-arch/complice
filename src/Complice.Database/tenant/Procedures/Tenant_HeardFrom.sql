-- The optional "How did you hear about Complice?" (roadmap #57), asked once after the first policy is adopted instead
-- of during set-up (simplify review 2026-12-16, change 9). With @HeardFrom (one of the codes of CK_Tenant_HeardFrom),
-- records it when nothing is recorded yet; an unknown code is ignored. Returns Open = 1 while the business has an
-- owner (not an accountant's client) and no answer recorded, so the question is still asked.
CREATE PROCEDURE [tenant].[Tenant_HeardFrom]
    @TenantId  INT,
    @HeardFrom VARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @HeardFrom IN ('search', 'ai_assistant', 'accountant', 'word_of_mouth', 'social', 'association', 'other')
        UPDATE [tenant].[Tenant] SET [HeardFrom] = @HeardFrom
        WHERE [TenantId] = @TenantId AND [HeardFrom] IS NULL AND [IsArchived] = 0
          AND EXISTS (SELECT 1 FROM [auth].[AppUser] u WHERE u.[TenantId] = @TenantId);

    SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM [tenant].[Tenant] t
                                  WHERE t.[TenantId] = @TenantId AND t.[HeardFrom] IS NULL AND t.[IsArchived] = 0
                                    AND EXISTS (SELECT 1 FROM [auth].[AppUser] u WHERE u.[TenantId] = @TenantId))
                     THEN 1 ELSE 0 END AS BIT) AS [Open];
END;
