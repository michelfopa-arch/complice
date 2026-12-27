-- Requests about personal information not answered yet, for the owner's weekly reminder (roadmap #92). The reminder
-- service shows them to the owner only.
CREATE PROCEDURE [tenant].[PrivacyRequest_ListOpen]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT [PrivacyRequestId], [Reference], [RequesterKind], [RequestKind], [ReceivedOn], [AnsweredOn], [Answer], [Notes]
    FROM [tenant].[PrivacyRequest]
    WHERE [TenantId] = @TenantId AND [AnsweredOn] IS NULL
    ORDER BY [ReceivedOn], [PrivacyRequestId];
END;
