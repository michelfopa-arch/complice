-- The signatures that count for each policy in force: one row per (policy in force, employee) with the
-- first time they signed it. A signature counts when it is of the adoption in force, or of an earlier
-- adoption of the same template (or of the same own policy) whose wording in the language the employee read
-- is the same (same content hash: only the adoption date differs). Acknowledgments themselves never change (AD-7).
-- QuizAnswered: one of those signatures came after answering the policy's quiz.
CREATE FUNCTION [tenant].[fn_SignaturesInForce] (@TenantId INT)
RETURNS TABLE
AS
RETURN
    SELECT f.[AdoptedPolicyId], k.[EmployeeId], MIN(k.[SignedUtc]) AS [SignedUtc],
           CAST(MAX(CASE WHEN k.[QuizJson] IS NULL THEN 0 ELSE 1 END) AS BIT) AS [QuizAnswered]
    FROM [tenant].[fn_PoliciesInForce](@TenantId) f
    JOIN [tenant].[AdoptedPolicy] cur ON cur.[TenantId] = @TenantId AND cur.[AdoptedPolicyId] = f.[AdoptedPolicyId]
    JOIN [tenant].[AdoptedPolicy] signed ON signed.[TenantId] = @TenantId
    LEFT JOIN [rules].[TemplateVersion] sv ON sv.[TemplateVersionId] = signed.[TemplateVersionId]
    JOIN [tenant].[Acknowledgment] k ON k.[TenantId] = @TenantId AND k.[AdoptedPolicyId] = signed.[AdoptedPolicyId]
    WHERE (sv.[TemplateId] = f.[TemplateId] OR signed.[OwnPolicyId] = f.[OwnPolicyId])
      AND (signed.[AdoptedPolicyId] = cur.[AdoptedPolicyId]
           OR (k.[Culture] = 'en' AND signed.[ContentHashEn] = cur.[ContentHashEn])
           OR (k.[Culture] = 'fr' AND signed.[ContentHashFr] = cur.[ContentHashFr]))
    GROUP BY f.[AdoptedPolicyId], k.[EmployeeId];
