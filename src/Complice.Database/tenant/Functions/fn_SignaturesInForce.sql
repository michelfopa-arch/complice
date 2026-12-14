-- The signatures that count for each policy in force: one row per (policy in force, employee) with the
-- first time they signed it. A signature counts when it is of the adoption in force, or of an earlier
-- adoption of the same template (or of the same own policy) whose wording in the language the employee read
-- is the same (same content hash: only the adoption date differs). Acknowledgments themselves never change (AD-7).
-- Signatures on paper recorded by the owner (QA-002) count by the same rule (tenant.fn_SignatureEvents).
-- SignedUtc: the first electronic signature when there is one, else the first paper one. PaperSignatureId: set only
-- when no electronic signature counts, so the app shows the signature as "on paper" and never as electronic.
-- QuizAnswered: one of those signatures came after answering the policy's quiz.
CREATE FUNCTION [tenant].[fn_SignaturesInForce] (@TenantId INT)
RETURNS TABLE
AS
RETURN
    SELECT f.[AdoptedPolicyId], k.[EmployeeId],
           ISNULL(MIN(CASE WHEN k.[PaperSignatureId] IS NULL THEN k.[SignedUtc] END), MIN(k.[SignedUtc])) AS [SignedUtc],
           CAST(MAX(CASE WHEN k.[QuizJson] IS NULL THEN 0 ELSE 1 END) AS BIT) AS [QuizAnswered],
           CASE WHEN COUNT(CASE WHEN k.[PaperSignatureId] IS NULL THEN 1 END) = 0 THEN MIN(k.[PaperSignatureId]) END AS [PaperSignatureId]
    FROM [tenant].[fn_PoliciesInForce](@TenantId) f
    JOIN [tenant].[AdoptedPolicy] cur ON cur.[TenantId] = @TenantId AND cur.[AdoptedPolicyId] = f.[AdoptedPolicyId]
    JOIN [tenant].[AdoptedPolicy] signed ON signed.[TenantId] = @TenantId
    LEFT JOIN [rules].[TemplateVersion] sv ON sv.[TemplateVersionId] = signed.[TemplateVersionId]
    JOIN [tenant].[fn_SignatureEvents](@TenantId) k ON k.[AdoptedPolicyId] = signed.[AdoptedPolicyId]
    WHERE (sv.[TemplateId] = f.[TemplateId] OR signed.[OwnPolicyId] = f.[OwnPolicyId])
      AND (signed.[AdoptedPolicyId] = cur.[AdoptedPolicyId]
           OR (k.[Culture] = 'en' AND signed.[ContentHashEn] = cur.[ContentHashEn])
           OR (k.[Culture] = 'fr' AND signed.[ContentHashFr] = cur.[ContentHashFr]))
    GROUP BY f.[AdoptedPolicyId], k.[EmployeeId];
