-- Keeps one uploaded PDF as a draft of the business's own policy (roadmap #109, step 1). The app checked the file
-- (Complice.Core.Contracts.ContractPdf) and saved it before. Returns the OwnPolicyDraftId.
-- Errors: 50060 PLAN_REQUIRED (a paid plan or the trial), 50169 OWN_POLICY_DRAFTS_FULL (20 drafts already waiting).
CREATE PROCEDURE [tenant].[OwnPolicyDraft_Add]
    @TenantId    INT,
    @ActorUserId INT,
    @Title       NVARCHAR(200),
    @Language    VARCHAR(4),
    @FileKey     NVARCHAR(400),
    @FileName    NVARCHAR(200),
    @FileSize    INT,
    @PageCount   INT,
    @FileHash    BINARY(32)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    BEGIN TRANSACTION;

    -- UPDLOCK: two uploads at once never go past the limit.
    IF (SELECT COUNT(*) FROM [tenant].[OwnPolicyDraft] WITH (UPDLOCK, HOLDLOCK) WHERE [TenantId] = @TenantId) >= 20
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50169, N'OWN_POLICY_DRAFTS_FULL', 1;
    END;

    INSERT INTO [tenant].[OwnPolicyDraft] ([TenantId], [Title], [Language], [FileKey], [FileName], [FileSize], [PageCount], [FileHash], [CreatedByUserId])
    VALUES (@TenantId, LEFT(ISNULL(NULLIF(LTRIM(RTRIM(@Title)), N''), @FileName), 200), @Language, @FileKey, @FileName, @FileSize, @PageCount, @FileHash, @ActorUserId);

    COMMIT TRANSACTION;

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS [OwnPolicyDraftId];
END;
