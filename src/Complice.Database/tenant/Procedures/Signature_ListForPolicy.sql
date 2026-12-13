-- For the policy in force of one template: each active employee, whether they signed it, and when
-- they were last asked. Result 1: the policy in force (no row if never adopted). Result 2: employees.
-- @TemplateCode "own-{OwnPolicyId}" names one of the business's own policies (roadmap #40).
CREATE PROCEDURE [tenant].[Signature_ListForPolicy]
    @TenantId     INT,
    @TemplateCode VARCHAR(60)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OwnPolicyId INT = CASE WHEN @TemplateCode LIKE 'own-%' THEN TRY_CAST(SUBSTRING(@TemplateCode, 5, 20) AS INT) END;
    DECLARE @AdoptedPolicyId INT =
        (SELECT f.[AdoptedPolicyId]
         FROM [tenant].[fn_PoliciesInForce](@TenantId) f
         JOIN [rules].[Template] t ON t.[TemplateId] = f.[TemplateId]
         JOIN [tenant].[Tenant] tn ON tn.[TenantId] = @TenantId AND tn.[JurisdictionCode] = t.[JurisdictionCode]
         WHERE t.[TemplateCode] = @TemplateCode);
    IF @OwnPolicyId IS NOT NULL
        SET @AdoptedPolicyId = (SELECT [AdoptedPolicyId] FROM [tenant].[fn_PoliciesInForce](@TenantId) WHERE [OwnPolicyId] = @OwnPolicyId);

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
