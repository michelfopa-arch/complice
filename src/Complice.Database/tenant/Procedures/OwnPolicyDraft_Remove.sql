-- Removes a draft of an own policy (roadmap #109) before it is adopted. A draft is not a record: the row goes, and the
-- app deletes its file. Returns the FileKey of the draft removed; no row when unknown or of another business.
CREATE PROCEDURE [tenant].[OwnPolicyDraft_Remove]
    @TenantId         INT,
    @OwnPolicyDraftId INT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM [tenant].[OwnPolicyDraft]
    OUTPUT deleted.[FileKey]
    WHERE [TenantId] = @TenantId AND [OwnPolicyDraftId] = @OwnPolicyDraftId;
END;
