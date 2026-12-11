-- Signatures across all policies in force: how many (employee, policy) pairs are signed out of all pairs.
CREATE PROCEDURE [tenant].[Signature_Summary]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT COUNT(*) AS [Expected],
           COUNT(k.[EmployeeId]) AS [Signed]
    FROM [tenant].[fn_PoliciesInForce](@TenantId) f
    CROSS JOIN [tenant].[Employee] e
    LEFT JOIN [tenant].[fn_SignaturesInForce](@TenantId) k ON k.[EmployeeId] = e.[EmployeeId] AND k.[AdoptedPolicyId] = f.[AdoptedPolicyId]
    WHERE e.[TenantId] = @TenantId AND e.[IsArchived] = 0;
END;
