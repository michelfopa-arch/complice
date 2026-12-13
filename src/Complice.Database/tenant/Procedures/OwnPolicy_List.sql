-- The business's own policies in force (roadmap #40), with the title of their latest adoption, oldest first.
CREATE PROCEDURE [tenant].[OwnPolicy_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT o.[OwnPolicyId], o.[ObligationCode], a.[AdoptedPolicyId], a.[AdoptedOn], a.[TitleEn], a.[TitleFr]
    FROM [tenant].[fn_PoliciesInForce](@TenantId) f
    JOIN [tenant].[OwnPolicy] o ON o.[TenantId] = @TenantId AND o.[OwnPolicyId] = f.[OwnPolicyId]
    JOIN [tenant].[AdoptedPolicy] a ON a.[TenantId] = @TenantId AND a.[AdoptedPolicyId] = f.[AdoptedPolicyId]
    ORDER BY o.[OwnPolicyId];
END;
