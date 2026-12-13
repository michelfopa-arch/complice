-- What an employee sees on their signing page: who they are, the business, and the adopted policy.
-- Runs on a connection for the token's business (Row-Level Security).
-- IsInForce is 0 when the business has adopted the template again since: this text was replaced.
-- For one of the business's own policies (roadmap #40), TemplateCode is "own-{OwnPolicyId}" and the text comes with it.
CREATE PROCEDURE [tenant].[SigningPage_Get]
    @TenantId        INT,
    @EmployeeId      INT,
    @AdoptedPolicyId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT e.[FullName], e.[PreferredCulture], tn.[LegalName], tn.[JurisdictionCode], tn.[LogoFileKey], tn.[LogoContentType],
           COALESCE(t.[TemplateCode], 'own-' + CAST(a.[OwnPolicyId] AS VARCHAR(20))) AS [TemplateCode],
           a.[TemplateVersionId], a.[ValuesJson], a.[AdoptedOn],
           a.[OwnPolicyId], a.[TitleEn], a.[TitleFr], a.[BodyEn], a.[BodyFr],
           CAST(CASE WHEN EXISTS (SELECT 1 FROM [tenant].[fn_PoliciesInForce](@TenantId) f
                                  WHERE f.[AdoptedPolicyId] = a.[AdoptedPolicyId]) THEN 1 ELSE 0 END AS BIT) AS [IsInForce],
           COALESCE(
               (SELECT MIN(k.[SignedUtc]) FROM [tenant].[Acknowledgment] k
                WHERE k.[TenantId] = @TenantId AND k.[EmployeeId] = @EmployeeId AND k.[AdoptedPolicyId] = @AdoptedPolicyId),
               -- or an earlier signature of the same wording, which still counts
               (SELECT s.[SignedUtc] FROM [tenant].[fn_SignaturesInForce](@TenantId) s
                WHERE s.[EmployeeId] = @EmployeeId AND s.[AdoptedPolicyId] = @AdoptedPolicyId)) AS [SignedUtc]
    FROM [tenant].[Employee] e
    JOIN [tenant].[Tenant] tn ON tn.[TenantId] = e.[TenantId]
    JOIN [tenant].[AdoptedPolicy] a ON a.[TenantId] = e.[TenantId] AND a.[AdoptedPolicyId] = @AdoptedPolicyId
    LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = a.[TemplateVersionId]
    LEFT JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
    WHERE e.[TenantId] = @TenantId AND e.[EmployeeId] = @EmployeeId;
END;
