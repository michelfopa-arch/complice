-- The policy in force for a template: the business's latest adoption. No row if never adopted.
CREATE PROCEDURE [tenant].[AdoptedPolicy_GetLatest]
    @TenantId     INT,
    @TemplateCode VARCHAR(60)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) a.[AdoptedPolicyId], a.[TemplateVersionId], a.[ValuesJson], a.[AdoptedOn], a.[AdoptedUtc],
           COALESCE(u.[DisplayName], u.[Email]) AS [AdoptedBy], tn.[LegalName]
    FROM [tenant].[AdoptedPolicy] a
    JOIN [tenant].[Tenant] tn ON tn.[TenantId] = a.[TenantId]
    JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = a.[TemplateVersionId]
    JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId] AND t.[JurisdictionCode] = tn.[JurisdictionCode]
    JOIN [auth].[AppUser] u ON u.[UserId] = a.[AdoptedByUserId]
    WHERE a.[TenantId] = @TenantId AND t.[TemplateCode] = @TemplateCode
    ORDER BY a.[AdoptedPolicyId] DESC;
END;
