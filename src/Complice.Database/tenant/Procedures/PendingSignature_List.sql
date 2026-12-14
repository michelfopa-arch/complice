-- Every policy someone still has to sign (tenant.fn_PendingSignatures, roadmap #87): the app builds one email per
-- person from it, listing that person's policies. Run on a connection for the business.
CREATE PROCEDURE [tenant].[PendingSignature_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [EmployeeId], [AdoptedPolicyId] FROM [tenant].[fn_PendingSignatures](@TenantId) ORDER BY [EmployeeId], [AdoptedPolicyId];
END;
