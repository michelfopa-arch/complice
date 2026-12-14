-- Every (employee, policy in force) that still needs a signature (roadmap #87): active employees, policies in force,
-- no signature that counts (tenant.fn_SignaturesInForce, so paper and an earlier identical wording count).
-- The one definition used by the per-person signing link, sending and the new-hire pack.
-- Policies whose template has a newer version are included: signing the version in force is still useful.
CREATE FUNCTION [tenant].[fn_PendingSignatures] (@TenantId INT)
RETURNS TABLE
AS
RETURN
    SELECT e.[EmployeeId], f.[AdoptedPolicyId]
    FROM [tenant].[Employee] e
    CROSS JOIN [tenant].[fn_PoliciesInForce](@TenantId) f
    WHERE e.[TenantId] = @TenantId AND e.[IsArchived] = 0
      AND NOT EXISTS (SELECT 1 FROM [tenant].[fn_SignaturesInForce](@TenantId) s
                      WHERE s.[EmployeeId] = e.[EmployeeId] AND s.[AdoptedPolicyId] = f.[AdoptedPolicyId]);
