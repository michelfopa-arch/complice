-- The policies in force for a business: its latest adoption of each template.
CREATE FUNCTION [tenant].[fn_PoliciesInForce] (@TenantId INT)
RETURNS TABLE
AS
RETURN
    SELECT [AdoptedPolicyId], [TemplateId]
    FROM
    (
        SELECT a.[AdoptedPolicyId], v.[TemplateId],
               ROW_NUMBER() OVER (PARTITION BY v.[TemplateId] ORDER BY a.[AdoptedPolicyId] DESC) AS [Rank]
        FROM [tenant].[AdoptedPolicy] a
        JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = a.[TemplateVersionId]
        WHERE a.[TenantId] = @TenantId
    ) latest
    WHERE [Rank] = 1;
