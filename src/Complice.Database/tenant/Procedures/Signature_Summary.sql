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
    OUTER APPLY (SELECT TOP (1) a.[EmployeeId] FROM [tenant].[Acknowledgment] a
                 WHERE a.[TenantId] = @TenantId AND a.[EmployeeId] = e.[EmployeeId] AND a.[AdoptedPolicyId] = f.[AdoptedPolicyId]) k
    WHERE e.[TenantId] = @TenantId AND e.[IsArchived] = 0;
END;
