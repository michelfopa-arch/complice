-- The business's requests about personal information (roadmap #92): open ones first, the soonest to answer at the top,
-- then the answered ones, newest first. Only for the owner: returns nothing to anyone else.
CREATE PROCEDURE [tenant].[PrivacyRequest_List]
    @TenantId    INT,
    @ActorUserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.[PrivacyRequestId], r.[Reference], r.[RequesterKind], r.[RequestKind], r.[ReceivedOn], r.[AnsweredOn], r.[Answer], r.[Notes]
    FROM [tenant].[PrivacyRequest] r
    WHERE r.[TenantId] = @TenantId
      AND EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId AND [Role] = 'owner')
    ORDER BY CASE WHEN r.[AnsweredOn] IS NULL THEN 0 ELSE 1 END,
             CASE WHEN r.[AnsweredOn] IS NULL THEN r.[ReceivedOn] END,
             r.[AnsweredOn] DESC, r.[PrivacyRequestId] DESC;
END;
