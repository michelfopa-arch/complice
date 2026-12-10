-- What an employee sees on their signing page: who they are, the business, and the adopted policy.
-- Runs on a connection for the token's business (Row-Level Security).
CREATE PROCEDURE [tenant].[SigningPage_Get]
    @TenantId        INT,
    @EmployeeId      INT,
    @AdoptedPolicyId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT e.[FullName], e.[PreferredCulture], tn.[LegalName], tn.[JurisdictionCode], t.[TemplateCode],
           a.[TemplateVersionId], a.[ValuesJson], a.[AdoptedOn],
           (SELECT MIN(k.[SignedUtc]) FROM [tenant].[Acknowledgment] k
            WHERE k.[TenantId] = @TenantId AND k.[EmployeeId] = @EmployeeId AND k.[AdoptedPolicyId] = @AdoptedPolicyId) AS [SignedUtc]
    FROM [tenant].[Employee] e
    JOIN [tenant].[Tenant] tn ON tn.[TenantId] = e.[TenantId]
    JOIN [tenant].[AdoptedPolicy] a ON a.[TenantId] = e.[TenantId] AND a.[AdoptedPolicyId] = @AdoptedPolicyId
    JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = a.[TemplateVersionId]
    JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
    WHERE e.[TenantId] = @TenantId AND e.[EmployeeId] = @EmployeeId;
END;
