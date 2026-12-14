-- Businesses that may be due a policy update notice (roadmap #72): a new template version to announce that they were
-- not checked against yet. Reads only auth, rules and ops tables, so it works without a tenant in the session; whether
-- the version concerns the business is decided per business by tenant.PolicyUpdateEmail_Next.
CREATE PROCEDURE [ops].[PolicyUpdateEmail_ListDue]
    @Today DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Today = COALESCE(@Today, [rules].[fn_Today]());

    SELECT DISTINCT u.[TenantId]
    FROM [auth].[AppUser] u
    CROSS JOIN [rules].[fn_TemplateVersionsToAnnounce](@Today) v
    WHERE u.[TenantId] IS NOT NULL AND u.[DeletedUtc] IS NULL
      AND NOT EXISTS (SELECT 1 FROM [ops].[PolicyUpdateEmail] p WHERE p.[TenantId] = u.[TenantId] AND p.[TemplateVersionId] = v.[TemplateVersionId])
    ORDER BY u.[TenantId];
END;
