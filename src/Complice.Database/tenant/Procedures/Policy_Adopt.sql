-- Adopts the current version of a template with the business's answers (@ValuesJson: {"field_code":"value"}).
-- A field to translate is answered per language ("field_code:en", "field_code:fr"): one language is enough.
-- Inserts (AD-7), except for a double click: when the latest adoption of this template is the same version with the
-- same answers and date by the same person, recorded since the form was shown (@FormOpenedUtc; without it, in the last
-- 60 seconds), its id is returned and nothing is added (quality loop round 3, LR3-01: a double click on Adopt made two
-- identical adoptions, two journal entries and two usage counts). Writes 'policy.adopted' or 'policy.updated' in the journal (roadmap #93). When the template's obligation applies to the business, also records it as done
-- on @AdoptedOn. Returns the new AdoptedPolicyId.
-- Errors: 50031 COMPLETED_DATE_INVALID, 50040 FIELDS_MISSING, 50041 TEMPLATE_VERSION_NOT_CURRENT,
-- 50060 PLAN_REQUIRED (the free plan keeps one policy: it can update that one, not adopt a second. A policy
-- bought once is adopted outside that limit, in any version published up to 12 months after buying: roadmap #23).
CREATE PROCEDURE [tenant].[Policy_Adopt]
    @TenantId          INT,
    @ActorUserId       INT,
    @TemplateVersionId INT,
    @ValuesJson        NVARCHAR(MAX),
    @AdoptedOn         DATE,
    @ContentHashEn     BINARY(32) = NULL,  -- the text without its date, per language (see tenant.AdoptedPolicy)
    @ContentHashFr     BINARY(32) = NULL,
    @FormOpenedUtc     DATETIME2(0) = NULL,  -- roadmap #87: when the form was first shown; kept only within the last 30 days
    @AdoptedVia        VARCHAR(10) = NULL    -- 'form' or 'guided'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- A time sent by the browser is a measure, not evidence: one that makes no sense is left out rather than refused.
    IF @FormOpenedUtc > SYSUTCDATETIME() OR @FormOpenedUtc < DATEADD(DAY, -30, SYSUTCDATETIME()) SET @FormOpenedUtc = NULL;
    IF @AdoptedVia NOT IN ('form', 'guided') SET @AdoptedVia = NULL;

    DECLARE @Today DATE = [rules].[fn_Today]();
    IF @AdoptedOn IS NULL OR @AdoptedOn > @Today OR @AdoptedOn < '2000-01-01'
        THROW 50031, N'COMPLETED_DATE_INVALID', 1;

    DECLARE @JurisdictionCode CHAR(2) =
        (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [IsArchived] = 0);

    DECLARE @ObligationCode VARCHAR(60), @VersionLabel VARCHAR(20), @TemplateId INT, @TemplateCode VARCHAR(60);
    SELECT @ObligationCode = t.[ObligationCode], @VersionLabel = v.[VersionLabel], @TemplateId = t.[TemplateId], @TemplateCode = t.[TemplateCode]
    FROM [rules].[TemplateVersion] v
    JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
    JOIN [rules].[fn_CurrentTemplateVersion](@Today) cv ON cv.[TemplateVersionId] = v.[TemplateVersionId]
    WHERE v.[TemplateVersionId] = @TemplateVersionId AND t.[JurisdictionCode] = @JurisdictionCode;

    IF @ObligationCode IS NULL
        THROW 50041, N'TEMPLATE_VERSION_NOT_CURRENT', 1;

    IF ISJSON(@ValuesJson) <> 1 OR EXISTS
        (SELECT 1 FROM [rules].[TemplateField] f
         WHERE f.[TemplateVersionId] = @TemplateVersionId AND f.[IsRequired] = 1
           AND COALESCE(
                   NULLIF(LTRIM(RTRIM(JSON_VALUE(@ValuesJson, N'$."' + f.[FieldCode] + N'"'))), N''),
                   NULLIF(LTRIM(RTRIM(JSON_VALUE(@ValuesJson, N'$."' + f.[FieldCode] + N':en"'))), N''),
                   NULLIF(LTRIM(RTRIM(JSON_VALUE(@ValuesJson, N'$."' + f.[FieldCode] + N':fr"'))), N'')) IS NULL)
        THROW 50040, N'FIELDS_MISSING', 1;

    -- Free plan: this version is bought, or this is the one free policy (bought policies do not use it up).
    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
       AND NOT EXISTS (SELECT 1 FROM [billing].[fn_PolicyBought](@TenantId, @TemplateId) b
                       JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = @TemplateVersionId
                       WHERE v.[PublishedOn] <= CAST(b.[UpdatesUntil] AS DATE))
       AND EXISTS (SELECT 1 FROM [tenant].[fn_PoliciesInForce](@TenantId) p
                   WHERE p.[TemplateId] <> @TemplateId
                     AND NOT EXISTS (SELECT 1 FROM [billing].[fn_PolicyBought](@TenantId, p.[TemplateId]) b WHERE b.[UpdatesUntil] IS NOT NULL))
        THROW 50060, N'PLAN_REQUIRED', 1;

    DECLARE @AnswersJson NVARCHAR(MAX) =
        (SELECT [QuestionCode] AS [q], [OptionCode] AS [o] FROM [tenant].[TenantProfileAnswer] WHERE [TenantId] = @TenantId FOR JSON PATH);
    DECLARE @ObligationId INT =
        (SELECT TOP (1) o.[ObligationId]
         FROM [rules].[fn_ObligationsForAnswers](@JurisdictionCode, @Today, @AnswersJson) f
         JOIN [rules].[Obligation] o ON o.[ObligationId] = f.[ObligationId]
         WHERE o.[ObligationCode] = @ObligationCode);

    -- Counted as an update when the business already adopted this template (roadmap #19).
    DECLARE @UsageEvent VARCHAR(40) = CASE WHEN EXISTS
        (SELECT 1 FROM [tenant].[AdoptedPolicy] ap JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = ap.[TemplateVersionId]
         WHERE ap.[TenantId] = @TenantId AND v.[TemplateId] = @TemplateId) THEN 'policy.updated' ELSE 'policy.adopted' END;

    BEGIN TRANSACTION;

    -- LR3-01: two clicks of the same form run one after the other, so the second one sees the first one's row.
    DECLARE @LockName NVARCHAR(255) = CONCAT(N'tenant.Policy_Adopt:', @TenantId, N':', @TemplateId);
    EXEC sp_getapplock @Resource = @LockName, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;

    DECLARE @Same INT;
    SELECT TOP (1) @Same = CASE WHEN ap.[TemplateVersionId] = @TemplateVersionId AND ap.[ValuesJson] = @ValuesJson
                                     AND ap.[AdoptedOn] = @AdoptedOn AND ap.[AdoptedByUserId] = @ActorUserId
                                     AND (ap.[ContentHashEn] = @ContentHashEn OR (ap.[ContentHashEn] IS NULL AND @ContentHashEn IS NULL))
                                     AND (ap.[ContentHashFr] = @ContentHashFr OR (ap.[ContentHashFr] IS NULL AND @ContentHashFr IS NULL))
                                     AND ap.[AdoptedUtc] >= COALESCE(DATEADD(SECOND, -1, @FormOpenedUtc), DATEADD(SECOND, -60, SYSUTCDATETIME()))
                                THEN ap.[AdoptedPolicyId] END
    FROM [tenant].[AdoptedPolicy] ap
    JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = ap.[TemplateVersionId]
    WHERE ap.[TenantId] = @TenantId AND v.[TemplateId] = @TemplateId
    ORDER BY ap.[AdoptedPolicyId] DESC;
    -- Roadmap #87, slice E: once adopted, the form's draft has served (also when the same text was already adopted).
    DELETE FROM [tenant].[PolicyDraft] WHERE [TenantId] = @TenantId AND [TemplateCode] = @TemplateCode;

    IF @Same IS NOT NULL
    BEGIN
        COMMIT TRANSACTION;
        SELECT @Same AS [AdoptedPolicyId];
        RETURN;
    END;

    INSERT INTO [tenant].[AdoptedPolicy] ([TenantId], [TemplateVersionId], [ValuesJson], [AdoptedOn], [AdoptedByUserId], [ContentHashEn], [ContentHashFr], [FormOpenedUtc], [AdoptedVia])
    VALUES (@TenantId, @TemplateVersionId, @ValuesJson, @AdoptedOn, @ActorUserId, @ContentHashEn, @ContentHashFr, @FormOpenedUtc, @AdoptedVia);
    DECLARE @AdoptedPolicyId INT = SCOPE_IDENTITY();

    IF @ObligationId IS NOT NULL
        INSERT INTO [tenant].[ObligationEvidence] ([TenantId], [ObligationId], [IsDone], [CompletedOn], [Note], [RecordedByUserId])
        VALUES (@TenantId, @ObligationId, 1, @AdoptedOn, N'Complice template v' + @VersionLabel, @ActorUserId);

    EXEC [ops].[Usage_Count] @EventCode = @UsageEvent, @JurisdictionCode = @JurisdictionCode, @Detail = @TemplateCode;

    -- Roadmap #93: the journal entry, with the fingerprint of the adopted row.
    DECLARE @LogDetail NVARCHAR(400) = CONCAT(@TemplateCode, N' v', @VersionLabel);
    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = @UsageEvent, @ActorUserId = @ActorUserId,
        @SubjectKind = 'adopted_policy', @SubjectId = @AdoptedPolicyId, @Detail = @LogDetail,
        @RecordKind = 'adopted_policy', @RecordId = @AdoptedPolicyId;

    COMMIT TRANSACTION;

    SELECT @AdoptedPolicyId AS [AdoptedPolicyId];
END;
