-- The owner deletes a case opened by mistake (roadmap #25). Returns 1 when deleted. Errors: 50080 OWNER_REQUIRED.
CREATE PROCEDURE [tenant].[ComplaintCase_Delete]
    @TenantId        INT,
    @ActorUserId     INT,
    @ComplaintCaseId INT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId AND [Role] = 'owner')
        THROW 50080, N'OWNER_REQUIRED', 1;
    DELETE FROM [tenant].[ComplaintCase] WHERE [ComplaintCaseId] = @ComplaintCaseId AND [TenantId] = @TenantId;
    SELECT CAST(@@ROWCOUNT AS BIT) AS [Deleted];
END;
