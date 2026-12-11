-- For the policy in force of one template: each active employee, whether they signed it, and when
-- they were last asked. Result 1: the policy in force (no row if never adopted). Result 2: employees.
CREATE PROCEDURE [tenant].[Signature_ListForPolicy]
    @TenantId     INT,
    @TemplateCode VARCHAR(60)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @AdoptedPolicyId INT =
        (SELECT f.[AdoptedPolicyId]
         FROM [tenant].[fn_PoliciesInForce](@TenantId) f
         JOIN [rules].[Template] t ON t.[TemplateId] = f.[TemplateId]
         JOIN [tenant].[Tenant] tn ON tn.[TenantId] = @TenantId AND tn.[JurisdictionCode] = t.[JurisdictionCode]
         WHERE t.[TemplateCode] = @TemplateCode);

    SELECT @AdoptedPolicyId AS [AdoptedPolicyId] WHERE @AdoptedPolicyId IS NOT NULL;

    SELECT e.[EmployeeId], e.[FullName], e.[Email], e.[PreferredCulture],
           (SELECT k.[SignedUtc] FROM [tenant].[fn_SignaturesInForce](@TenantId) k
            WHERE k.[EmployeeId] = e.[EmployeeId] AND k.[AdoptedPolicyId] = @AdoptedPolicyId) AS [SignedUtc],
           (SELECT MAX(s.[CreatedUtc]) FROM [auth].[SigningToken] s
            WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = e.[EmployeeId] AND s.[AdoptedPolicyId] = @AdoptedPolicyId) AS [LastRequestedUtc],
           ISNULL((SELECT k.[QuizAnswered] FROM [tenant].[fn_SignaturesInForce](@TenantId) k
            WHERE k.[EmployeeId] = e.[EmployeeId] AND k.[AdoptedPolicyId] = @AdoptedPolicyId), 0) AS [QuizAnswered]
    FROM [tenant].[Employee] e
    WHERE e.[TenantId] = @TenantId AND e.[IsArchived] = 0 AND @AdoptedPolicyId IS NOT NULL
    ORDER BY e.[FullName];
END;
