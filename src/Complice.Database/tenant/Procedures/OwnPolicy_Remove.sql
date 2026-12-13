-- Takes one of the business's own policies out of the policies in force (roadmap #40). Its adoptions and signatures
-- stay as history, and an obligation it recorded as done stays done. Returns 1 when removed, 0 when unknown or
-- already removed.
CREATE PROCEDURE [tenant].[OwnPolicy_Remove]
    @TenantId    INT,
    @ActorUserId INT,
    @OwnPolicyId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [tenant].[OwnPolicy]
    SET [RemovedUtc] = SYSUTCDATETIME(), [RemovedByUserId] = @ActorUserId
    WHERE [TenantId] = @TenantId AND [OwnPolicyId] = @OwnPolicyId AND [RemovedUtc] IS NULL;

    SELECT @@ROWCOUNT AS [Removed];
END;
