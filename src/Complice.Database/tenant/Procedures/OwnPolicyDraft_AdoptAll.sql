-- "Adopt all" on the review screen of uploaded PDFs (roadmap #109, step 1): each draft listed in @DraftsJson becomes
-- one of the business's own policies, adopted on @AdoptedOn, with the review the owner chose (@ReviewMonths 12, 24 or
-- 0, roadmap #108). Insert-only like tenant.OwnPolicy_Save: one OwnPolicy and one AdoptedPolicy per draft, the file kept
-- as uploaded (its SHA-256 is the content hash in both languages: employees sign the file). The drafts are then deleted.
-- Only the drafts the owner saw (listed) are adopted, all or none.
-- @DraftsJson: [{"id":12,"title":"Dress code","language":"en|fr|both","obligation":"harassment_policy" or null}].
-- The title is in the document's languages; in Québec a document in English only is refused (Charter of the French
-- language). An obligation, when given, is recorded as done as in OwnPolicy_Save (the page asks for the attestation).
-- Returns the number of policies adopted.
-- Errors: 50031 COMPLETED_DATE_INVALID, 50107 OWN_POLICY_TEXT_MISSING (a title missing or too long, or English only in
-- Québec), 50108 OWN_POLICY_NOT_FOUND (a draft unknown or already adopted), 50109 OBLIGATION_INVALID,
-- 50060 PLAN_REQUIRED, 50168 REVIEW_INVALID.
CREATE PROCEDURE [tenant].[OwnPolicyDraft_AdoptAll]
    @TenantId     INT,
    @ActorUserId  INT,
    @AdoptedOn    DATE,
    @ReviewMonths TINYINT,
    @DraftsJson   NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today DATE = [rules].[fn_Today]();
    IF @AdoptedOn IS NULL OR @AdoptedOn > @Today OR @AdoptedOn < '2000-01-01'
        THROW 50031, N'COMPLETED_DATE_INVALID', 1;
    IF @ReviewMonths IS NULL OR @ReviewMonths NOT IN (0, 12, 24)
        THROW 50168, N'REVIEW_INVALID', 1;

    DECLARE @JurisdictionCode CHAR(2) =
        (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [IsArchived] = 0);
    IF @JurisdictionCode IS NULL
        THROW 50024, N'TENANT_NOT_FOUND', 1;
    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    -- QA pre-pilot m-09: as tenant.OwnPolicy_Save, the business's name and the signer saved in key people at adoption,
    -- so "adopted on ... by ..." names the person, not the login email.
    DECLARE @ValuesJson NVARCHAR(MAX) = (SELECT t.[LegalName] AS [business_name],
        (SELECT kp.[FullName] FROM [tenant].[KeyPerson] kp WHERE kp.[TenantId] = t.[TenantId] AND kp.[RoleCode] = 'signer') AS [adopted_by_name]
        FROM [tenant].[Tenant] t WHERE t.[TenantId] = @TenantId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

    DECLARE @Given TABLE ([Seq] INT IDENTITY(1, 1) PRIMARY KEY, [DraftId] INT, [Title] NVARCHAR(400), [Language] VARCHAR(10), [ObligationCode] VARCHAR(60));
    IF ISJSON(@DraftsJson) = 1
        INSERT INTO @Given ([DraftId], [Title], [Language], [ObligationCode])
        SELECT [id], NULLIF(LTRIM(RTRIM([title])), N''), [language], NULLIF(LTRIM(RTRIM([obligation])), '')
        FROM OPENJSON(@DraftsJson) WITH ([id] INT, [title] NVARCHAR(400), [language] VARCHAR(10), [obligation] VARCHAR(60));

    IF NOT EXISTS (SELECT 1 FROM @Given)
       OR EXISTS (SELECT [DraftId] FROM @Given GROUP BY [DraftId] HAVING COUNT(*) > 1)
       OR EXISTS (SELECT 1 FROM @Given WHERE [DraftId] IS NULL)
        THROW 50108, N'OWN_POLICY_NOT_FOUND', 1;
    IF EXISTS (SELECT 1 FROM @Given WHERE [Title] IS NULL OR LEN([Title]) > 200 OR ISNULL([Language], '') NOT IN ('en', 'fr', 'both')
                                      OR (@JurisdictionCode = 'QC' AND [Language] = 'en'))
        THROW 50107, N'OWN_POLICY_TEXT_MISSING', 1;
    IF EXISTS (SELECT 1 FROM @Given g WHERE g.[ObligationCode] IS NOT NULL AND NOT EXISTS
                  (SELECT 1 FROM [rules].[Template] t WHERE t.[JurisdictionCode] = @JurisdictionCode AND t.[ObligationCode] = g.[ObligationCode]))
        THROW 50109, N'OBLIGATION_INVALID', 1;

    DECLARE @AnswersJson NVARCHAR(MAX) =
        (SELECT [QuestionCode] AS [q], [OptionCode] AS [o] FROM [tenant].[TenantProfileAnswer] WHERE [TenantId] = @TenantId FOR JSON PATH);
    DECLARE @Applies TABLE ([ObligationCode] VARCHAR(60) PRIMARY KEY, [ObligationId] INT);
    INSERT INTO @Applies
    SELECT o.[ObligationCode], MIN(o.[ObligationId])
    FROM [rules].[fn_ObligationsForAnswers](@JurisdictionCode, @Today, @AnswersJson) f
    JOIN [rules].[Obligation] o ON o.[ObligationId] = f.[ObligationId]
    WHERE o.[ObligationCode] IN (SELECT [ObligationCode] FROM @Given)
    GROUP BY o.[ObligationCode];

    BEGIN TRANSACTION;

    -- UPDLOCK: a second click (or another tab) waits, then finds the drafts gone and adopts nothing twice.
    IF (SELECT COUNT(*) FROM [tenant].[OwnPolicyDraft] d WITH (UPDLOCK, HOLDLOCK)
        JOIN @Given g ON g.[DraftId] = d.[OwnPolicyDraftId]
        WHERE d.[TenantId] = @TenantId) <> (SELECT COUNT(*) FROM @Given)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50108, N'OWN_POLICY_NOT_FOUND', 1;
    END;

    DECLARE @Seq INT = 1, @Count INT = (SELECT COUNT(*) FROM @Given), @OwnPolicyId INT, @ObligationId INT;
    WHILE @Seq <= @Count
    BEGIN
        DECLARE @DraftId INT, @Title NVARCHAR(200), @Language VARCHAR(10), @ObligationCode VARCHAR(60);
        SELECT @DraftId = [DraftId], @Title = [Title], @Language = [Language], @ObligationCode = [ObligationCode]
        FROM @Given WHERE [Seq] = @Seq;

        INSERT INTO [tenant].[OwnPolicy] ([TenantId], [ObligationCode], [CreatedByUserId], [ReviewMonths])
        VALUES (@TenantId, @ObligationCode, @ActorUserId, @ReviewMonths);
        SET @OwnPolicyId = SCOPE_IDENTITY();

        INSERT INTO [tenant].[AdoptedPolicy]
            ([TenantId], [TemplateVersionId], [OwnPolicyId], [TitleEn], [TitleFr], [BodyEn], [BodyFr], [ValuesJson], [AdoptedOn], [AdoptedByUserId],
             [ContentHashEn], [ContentHashFr], [FileKey], [FileName], [FileSize], [PageCount], [FileHash])
        SELECT @TenantId, NULL, @OwnPolicyId,
               CASE WHEN @Language IN ('en', 'both') THEN @Title END, CASE WHEN @Language IN ('fr', 'both') THEN @Title END,
               NULL, NULL, ISNULL(@ValuesJson, N'{}'), @AdoptedOn, @ActorUserId, d.[FileHash], d.[FileHash],
               d.[FileKey], d.[FileName], d.[FileSize], d.[PageCount], d.[FileHash]
        FROM [tenant].[OwnPolicyDraft] d
        WHERE d.[TenantId] = @TenantId AND d.[OwnPolicyDraftId] = @DraftId;

        SET @ObligationId = (SELECT [ObligationId] FROM @Applies WHERE [ObligationCode] = @ObligationCode);
        IF @ObligationId IS NOT NULL
            INSERT INTO [tenant].[ObligationEvidence] ([TenantId], [ObligationId], [IsDone], [CompletedOn], [Note], [RecordedByUserId])
            VALUES (@TenantId, @ObligationId, 1, @AdoptedOn, N'Own policy: ' + LEFT(@Title, 180), @ActorUserId);

        DELETE FROM [tenant].[OwnPolicyDraft] WHERE [TenantId] = @TenantId AND [OwnPolicyDraftId] = @DraftId;

        EXEC [ops].[Usage_Count] @EventCode = 'policy.adopted', @JurisdictionCode = @JurisdictionCode, @Detail = 'own-pdf';
        SET @Seq += 1;
    END;

    COMMIT TRANSACTION;

    SELECT @Count AS [Adopted];
END;
