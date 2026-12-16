-- The PDFs waiting to become the business's own policies (roadmap #109), oldest first.
CREATE PROCEDURE [tenant].[OwnPolicyDraft_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [OwnPolicyDraftId], [Title], [Language], [FileKey], [FileName], [FileSize], [PageCount], [FileHash], [CreatedUtc]
    FROM [tenant].[OwnPolicyDraft]
    WHERE [TenantId] = @TenantId
    ORDER BY [OwnPolicyDraftId];
END;
