-- Every signature of a business, whatever the way: signed through a link (tenant.Acknowledgment) or on paper and
-- recorded by the owner (tenant.PaperSignature, QA-002; removed records left out). PaperSignatureId is NULL for an
-- electronic signature. SignedUtc of a paper signature is its date at midnight. QuizJson is NULL on paper.
CREATE FUNCTION [tenant].[fn_SignatureEvents] (@TenantId INT)
RETURNS TABLE
AS
RETURN
    SELECT k.[EmployeeId], k.[AdoptedPolicyId], k.[SignedUtc], k.[Culture], k.[QuizJson], CAST(NULL AS INT) AS [PaperSignatureId]
    FROM [tenant].[Acknowledgment] k
    WHERE k.[TenantId] = @TenantId
    UNION ALL
    SELECT p.[EmployeeId], p.[AdoptedPolicyId], CAST(p.[SignedOn] AS DATETIME2(0)), p.[Culture], NULL, p.[PaperSignatureId]
    FROM [tenant].[PaperSignature] p
    WHERE p.[TenantId] = @TenantId AND p.[RemovedUtc] IS NULL;
