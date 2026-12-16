-- The business's own policies in force (roadmap #40), with the title of their latest adoption, oldest first.
-- ReviewMonths and NextReviewOn (roadmap #108): the review the owner chose, counted from the latest adoption's date
-- (NULL when the owner chose no reminder). FileName and PageCount: set when the policy is a PDF (roadmap #109).
CREATE PROCEDURE [tenant].[OwnPolicy_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT o.[OwnPolicyId], o.[ObligationCode], a.[AdoptedPolicyId], a.[AdoptedOn], a.[TitleEn], a.[TitleFr],
           o.[ReviewMonths],
           CASE WHEN o.[ReviewMonths] > 0 THEN DATEADD(MONTH, o.[ReviewMonths], a.[AdoptedOn]) END AS [NextReviewOn],
           a.[FileName], a.[PageCount]
    FROM [tenant].[fn_PoliciesInForce](@TenantId) f
    JOIN [tenant].[OwnPolicy] o ON o.[TenantId] = @TenantId AND o.[OwnPolicyId] = f.[OwnPolicyId]
    JOIN [tenant].[AdoptedPolicy] a ON a.[TenantId] = @TenantId AND a.[AdoptedPolicyId] = f.[AdoptedPolicyId]
    ORDER BY o.[OwnPolicyId];
END;
