-- Saves a policy the business wrote itself (roadmap #40): creates it when @OwnPolicyId is NULL, and always adds an
-- adoption with the text (insert-only, like tenant.Policy_Adopt). A language counts when it has a title and a body;
-- one language is enough in Ontario, French is required in Québec (Charter of the French language: documents given
-- to employees are in French). @ObligationCode: an obligation of a template of the business's province that the owner
-- says this policy meets; when it applies to the business it is recorded as done on @AdoptedOn. Returns the OwnPolicyId.
-- @ReviewMonths (roadmap #108): when the owner wants to review it (12, 24, or 0 for no reminder); NULL keeps the
-- current choice (12 for a new policy). The next review counts from @AdoptedOn: saving a new version resets it.
-- A policy that is a PDF (roadmap #109, its latest adoption has a FileKey) stays a PDF: its new adoption keeps the
-- file, or the new one given (@NewFile*), with the titles given (a title counts alone, no body); the bodies are ignored. Its content hashes are the
-- file's SHA-256, so employees who signed the same file keep their signature.
-- Quality round 5: the business's name at adoption is kept in ValuesJson ({"business_name":...}), as tenant.Policy_Adopt
-- does for a template, so a {{business_name}} in the owner's text shows the name it was adopted and signed with: a
-- later rename never changes a signed text or breaks its proof.
-- QA pre-pilot m-09: the signer saved in key people at adoption is kept too ({"adopted_by_name":...}), so "adopted on
-- ... by ..." names the person, as the templates' "Adopted by (name)" box does, not the login email.
-- Errors: 50031 COMPLETED_DATE_INVALID, 50107 OWN_POLICY_TEXT_MISSING, 50108 OWN_POLICY_NOT_FOUND (unknown or removed),
-- 50109 OBLIGATION_INVALID, 50060 PLAN_REQUIRED (a paid plan or the trial), 50168 REVIEW_INVALID.
CREATE PROCEDURE [tenant].[OwnPolicy_Save]
    @TenantId       INT,
    @ActorUserId    INT,
    @OwnPolicyId    INT           = NULL,
    @ObligationCode VARCHAR(60)   = NULL,
    @TitleEn        NVARCHAR(200) = NULL,
    @TitleFr        NVARCHAR(200) = NULL,
    @BodyEn         NVARCHAR(MAX) = NULL,
    @BodyFr         NVARCHAR(MAX) = NULL,
    @AdoptedOn      DATE,
    @ContentHashEn  BINARY(32)    = NULL,  -- the text without its date, per language (see tenant.AdoptedPolicy)
    @ContentHashFr  BINARY(32)    = NULL,
    @ReviewMonths   TINYINT       = NULL,
    @NewFileKey     NVARCHAR(400) = NULL,  -- roadmap #109: a new PDF for a PDF policy (checked and stored by the app)
    @NewFileName    NVARCHAR(200) = NULL,
    @NewFileSize    INT           = NULL,
    @NewPageCount   INT           = NULL,
    @NewFileHash    BINARY(32)    = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today DATE = [rules].[fn_Today]();
    IF @AdoptedOn IS NULL OR @AdoptedOn > @Today OR @AdoptedOn < '2000-01-01'
        THROW 50031, N'COMPLETED_DATE_INVALID', 1;
    IF @ReviewMonths IS NOT NULL AND @ReviewMonths NOT IN (0, 12, 24)
        THROW 50168, N'REVIEW_INVALID', 1;

    SELECT @TitleEn = NULLIF(LTRIM(RTRIM(@TitleEn)), N''), @TitleFr = NULLIF(LTRIM(RTRIM(@TitleFr)), N''),
           @BodyEn = NULLIF(LTRIM(RTRIM(@BodyEn)), N''), @BodyFr = NULLIF(LTRIM(RTRIM(@BodyFr)), N''),
           @ObligationCode = NULLIF(LTRIM(RTRIM(@ObligationCode)), '');

    DECLARE @JurisdictionCode CHAR(2), @ValuesJson NVARCHAR(MAX);
    SELECT @JurisdictionCode = [JurisdictionCode],
           @ValuesJson = (SELECT t.[LegalName] AS [business_name],
                                 (SELECT kp.[FullName] FROM [tenant].[KeyPerson] kp
                                  WHERE kp.[TenantId] = t.[TenantId] AND kp.[RoleCode] = 'signer') AS [adopted_by_name]
                          FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
    FROM [tenant].[Tenant] t WHERE t.[TenantId] = @TenantId AND t.[IsArchived] = 0;
    IF @JurisdictionCode IS NULL
        THROW 50024, N'TENANT_NOT_FOUND', 1;

    IF @OwnPolicyId IS NOT NULL AND NOT EXISTS
        (SELECT 1 FROM [tenant].[OwnPolicy] WHERE [TenantId] = @TenantId AND [OwnPolicyId] = @OwnPolicyId AND [RemovedUtc] IS NULL)
        THROW 50108, N'OWN_POLICY_NOT_FOUND', 1;

    -- Roadmap #109: the file of a PDF policy, from its latest adoption.
    DECLARE @FileKey NVARCHAR(400), @FileName NVARCHAR(200), @FileSize INT, @PageCount INT, @FileHash BINARY(32);
    IF @OwnPolicyId IS NOT NULL
        SELECT TOP (1) @FileKey = [FileKey], @FileName = [FileName], @FileSize = [FileSize], @PageCount = [PageCount], @FileHash = [FileHash]
        FROM [tenant].[AdoptedPolicy]
        WHERE [TenantId] = @TenantId AND [OwnPolicyId] = @OwnPolicyId
        ORDER BY [AdoptedPolicyId] DESC;
    IF @FileKey IS NOT NULL AND @NewFileKey IS NOT NULL
        SELECT @FileKey = @NewFileKey, @FileName = @NewFileName, @FileSize = @NewFileSize, @PageCount = @NewPageCount, @FileHash = @NewFileHash;
    IF @FileKey IS NOT NULL
        SELECT @BodyEn = NULL, @BodyFr = NULL, @ContentHashEn = @FileHash, @ContentHashFr = @FileHash;

    -- Each language is complete (title and body, or a title for a PDF) or empty, at least one is complete, and French
    -- is there in Québec.
    IF (@FileKey IS NULL AND ((@TitleEn IS NULL AND @BodyEn IS NOT NULL) OR (@TitleEn IS NOT NULL AND @BodyEn IS NULL)
                              OR (@TitleFr IS NULL AND @BodyFr IS NOT NULL) OR (@TitleFr IS NOT NULL AND @BodyFr IS NULL)))
       OR (@TitleEn IS NULL AND @TitleFr IS NULL)
       OR (@JurisdictionCode = 'QC' AND @TitleFr IS NULL)
        THROW 50107, N'OWN_POLICY_TEXT_MISSING', 1;

    IF @ObligationCode IS NOT NULL AND NOT EXISTS
        (SELECT 1 FROM [rules].[Template] WHERE [JurisdictionCode] = @JurisdictionCode AND [ObligationCode] = @ObligationCode)
        THROW 50109, N'OBLIGATION_INVALID', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    DECLARE @AnswersJson NVARCHAR(MAX) =
        (SELECT [QuestionCode] AS [q], [OptionCode] AS [o] FROM [tenant].[TenantProfileAnswer] WHERE [TenantId] = @TenantId FOR JSON PATH);
    DECLARE @ObligationId INT =
        (SELECT TOP (1) o.[ObligationId]
         FROM [rules].[fn_ObligationsForAnswers](@JurisdictionCode, @Today, @AnswersJson) f
         JOIN [rules].[Obligation] o ON o.[ObligationId] = f.[ObligationId]
         WHERE o.[ObligationCode] = @ObligationCode);

    DECLARE @UsageEvent VARCHAR(40) = CASE WHEN @OwnPolicyId IS NULL THEN 'policy.adopted' ELSE 'policy.updated' END;

    BEGIN TRANSACTION;

    IF @OwnPolicyId IS NULL
    BEGIN
        INSERT INTO [tenant].[OwnPolicy] ([TenantId], [ObligationCode], [CreatedByUserId], [ReviewMonths])
        VALUES (@TenantId, @ObligationCode, @ActorUserId, ISNULL(@ReviewMonths, 12));
        SET @OwnPolicyId = SCOPE_IDENTITY();
    END
    ELSE
        UPDATE [tenant].[OwnPolicy] SET [ObligationCode] = @ObligationCode, [ReviewMonths] = ISNULL(@ReviewMonths, [ReviewMonths])
        WHERE [TenantId] = @TenantId AND [OwnPolicyId] = @OwnPolicyId;

    INSERT INTO [tenant].[AdoptedPolicy]
        ([TenantId], [TemplateVersionId], [OwnPolicyId], [TitleEn], [TitleFr], [BodyEn], [BodyFr], [ValuesJson], [AdoptedOn], [AdoptedByUserId], [ContentHashEn], [ContentHashFr],
         [FileKey], [FileName], [FileSize], [PageCount], [FileHash])
    VALUES (@TenantId, NULL, @OwnPolicyId, @TitleEn, @TitleFr, @BodyEn, @BodyFr, ISNULL(@ValuesJson, N'{}'), @AdoptedOn, @ActorUserId, @ContentHashEn, @ContentHashFr,
            @FileKey, @FileName, @FileSize, @PageCount, @FileHash);

    IF @ObligationId IS NOT NULL
        INSERT INTO [tenant].[ObligationEvidence] ([TenantId], [ObligationId], [IsDone], [CompletedOn], [Note], [RecordedByUserId])
        VALUES (@TenantId, @ObligationId, 1, @AdoptedOn, N'Own policy: ' + LEFT(CASE @JurisdictionCode WHEN 'QC' THEN COALESCE(@TitleFr, @TitleEn) ELSE COALESCE(@TitleEn, @TitleFr) END, 180), @ActorUserId);

    EXEC [ops].[Usage_Count] @EventCode = @UsageEvent, @JurisdictionCode = @JurisdictionCode, @Detail = 'own';

    COMMIT TRANSACTION;

    SELECT @OwnPolicyId AS [OwnPolicyId];
END;
