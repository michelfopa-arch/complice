-- The policies in force for a business: its latest adoption of each template, and of each of its own policies
-- not removed (roadmap #40). TemplateId is NULL for an own policy, OwnPolicyId NULL for a template.
CREATE FUNCTION [tenant].[fn_PoliciesInForce] (@TenantId INT)
RETURNS TABLE
AS
RETURN
    SELECT [AdoptedPolicyId], [TemplateId], [OwnPolicyId]
    FROM
    (
        SELECT a.[AdoptedPolicyId], v.[TemplateId], a.[OwnPolicyId],
               ROW_NUMBER() OVER (PARTITION BY v.[TemplateId], a.[OwnPolicyId] ORDER BY a.[AdoptedPolicyId] DESC) AS [Rank]
        FROM [tenant].[AdoptedPolicy] a
        LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = a.[TemplateVersionId]
        LEFT JOIN [tenant].[OwnPolicy] o ON o.[TenantId] = @TenantId AND o.[OwnPolicyId] = a.[OwnPolicyId]
        WHERE a.[TenantId] = @TenantId AND (a.[OwnPolicyId] IS NULL OR o.[RemovedUtc] IS NULL)
    ) latest
    WHERE [Rank] = 1;
