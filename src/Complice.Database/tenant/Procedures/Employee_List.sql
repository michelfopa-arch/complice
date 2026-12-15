-- The business's employees, with how many policies in force each has signed.
-- AddedAsNewHire: the owner's answer when adding the person by hand (0: already working here; QT-04).
CREATE PROCEDURE [tenant].[Employee_List]
    @TenantId        INT,
    @IncludeArchived BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @InForce TABLE ([AdoptedPolicyId] INT PRIMARY KEY);
    INSERT INTO @InForce SELECT [AdoptedPolicyId] FROM [tenant].[fn_PoliciesInForce](@TenantId);
    DECLARE @PolicyCount INT = (SELECT COUNT(*) FROM @InForce);
    DECLARE @Signed TABLE ([AdoptedPolicyId] INT, [EmployeeId] INT, PRIMARY KEY ([EmployeeId], [AdoptedPolicyId]));
    INSERT INTO @Signed SELECT [AdoptedPolicyId], [EmployeeId] FROM [tenant].[fn_SignaturesInForce](@TenantId);

    SELECT e.[EmployeeId], e.[FullName], e.[Email], e.[JobTitle], e.[PreferredCulture], e.[IsArchived], e.[StartedOn], e.[AddedAsNewHire],
           (SELECT COUNT(*) FROM @Signed s WHERE s.[EmployeeId] = e.[EmployeeId]) AS [SignedCount],
           @PolicyCount AS [PolicyCount]
    FROM [tenant].[Employee] e
    WHERE e.[TenantId] = @TenantId AND (@IncludeArchived = 1 OR e.[IsArchived] = 0)
    ORDER BY e.[IsArchived], e.[FullName];
END;
