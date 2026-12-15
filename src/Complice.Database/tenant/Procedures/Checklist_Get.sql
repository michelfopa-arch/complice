-- The first-run checklist on the dashboard (roadmap #16): what a new business has done so far.
-- Run on a connection for that tenant. One row.
CREATE PROCEDURE [tenant].[Checklist_Get]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        t.[ChecklistHiddenUtc],
        -- Templates and own policies (roadmap #40) in force; the link goes to the earliest of them.
        (SELECT COUNT(*) FROM [tenant].[fn_PoliciesInForce](@TenantId)) AS [PoliciesAdopted],
        (SELECT TOP (1) COALESCE(m.[TemplateCode], 'own-' + CAST(f.[OwnPolicyId] AS VARCHAR(20)))
         FROM [tenant].[fn_PoliciesInForce](@TenantId) f
         LEFT JOIN [rules].[Template] m ON m.[TemplateId] = f.[TemplateId]
         ORDER BY f.[AdoptedPolicyId]) AS [FirstTemplateCode],
        (SELECT COUNT(*) FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [IsArchived] = 0) AS [Employees],
        -- Roadmap #87: the people reached by a signing link (emailed or shown), not the number of links.
        (SELECT COUNT(DISTINCT [EmployeeId]) FROM [auth].[SigningToken] WHERE [TenantId] = @TenantId) AS [SignatureRequests]
    FROM [tenant].[Tenant] t
    WHERE t.[TenantId] = @TenantId;
END;
