-- Deletes a saved job posting (roadmap #121). Returns 1 when deleted, 0 when there was none or the actor is not a
-- person of this business.
CREATE PROCEDURE [tenant].[JobPosting_Delete]
    @TenantId     INT,
    @ActorUserId  INT,
    @JobPostingId INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM [tenant].[JobPosting]
    WHERE [JobPostingId] = @JobPostingId AND [TenantId] = @TenantId
      AND EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId);
    SELECT CAST(@@ROWCOUNT AS BIT) AS [Deleted];
END;
