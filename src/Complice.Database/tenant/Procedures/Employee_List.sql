-- The business's employees, with how many policies in force each has signed.
CREATE PROCEDURE [tenant].[Employee_List]
    @TenantId        INT,
    @IncludeArchived BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @InForce TABLE ([AdoptedPolicyId] INT PRIMARY KEY);
    INSERT INTO @InForce SELECT [AdoptedPolicyId] FROM [tenant].[fn_PoliciesInForce](@TenantId);
    DECLARE @PolicyCount INT = (SELECT COUNT(*) FROM @InForce);

    SELECT e.[EmployeeId], e.[FullName], e.[Email], e.[JobTitle], e.[PreferredCulture], e.[IsArchived],
           (SELECT COUNT(DISTINCT k.[AdoptedPolicyId])
            FROM [tenant].[Acknowledgment] k
            JOIN @InForce f ON f.[AdoptedPolicyId] = k.[AdoptedPolicyId]
            WHERE k.[TenantId] = @TenantId AND k.[EmployeeId] = e.[EmployeeId]) AS [SignedCount],
           @PolicyCount AS [PolicyCount]
    FROM [tenant].[Employee] e
    WHERE e.[TenantId] = @TenantId AND (@IncludeArchived = 1 OR e.[IsArchived] = 0)
    ORDER BY e.[IsArchived], e.[FullName];
END;
