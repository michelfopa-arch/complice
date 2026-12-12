-- The first-run checklist on the dashboard (roadmap #16): what a new business has done so far.
-- Run on a connection for that tenant. One row.
CREATE PROCEDURE [tenant].[Checklist_Get]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        t.[ChecklistHiddenUtc],
        (SELECT COUNT(DISTINCT m.[TemplateCode])
         FROM [tenant].[AdoptedPolicy] p JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = p.[TemplateVersionId] JOIN [rules].[Template] m ON m.[TemplateId] = v.[TemplateId]
         WHERE p.[TenantId] = @TenantId) AS [PoliciesAdopted],
        (SELECT TOP (1) m.[TemplateCode]
         FROM [tenant].[AdoptedPolicy] p JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = p.[TemplateVersionId] JOIN [rules].[Template] m ON m.[TemplateId] = v.[TemplateId]
         WHERE p.[TenantId] = @TenantId
         ORDER BY p.[AdoptedPolicyId]) AS [FirstTemplateCode],
        (SELECT COUNT(*) FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [IsArchived] = 0) AS [Employees],
        (SELECT COUNT(*) FROM [auth].[SigningToken] WHERE [TenantId] = @TenantId) AS [SignatureRequests]
    FROM [tenant].[Tenant] t
    WHERE t.[TenantId] = @TenantId;
END;
