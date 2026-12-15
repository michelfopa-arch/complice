-- Records that an employee signed the policy in force on paper (QA-002), with the date on the sheet and, optionally,
-- the scanned or photographed sheet (@FileKey, already saved by the app). It then counts as a signature
-- (tenant.fn_SignaturesInForce) and is shown as "on paper, recorded by ... on ...". Returns the new PaperSignatureId.
-- @Culture: the language of the text the employee read; anything else means the employee's preferred language.
-- Errors: 50052 POLICY_NOT_IN_FORCE, 50055 SIGNATURE_EMPLOYEE_INVALID (unknown or archived employee),
-- 50031 DATE_INVALID (before the policy was adopted, or in the future), 50056 ALREADY_SIGNED (a signature already
-- counts), 50060 PLAN_REQUIRED (collecting signatures is a paid feature).
-- @FileHash (roadmap #93): SHA-256 of the scan as uploaded. Writes 'paper.recorded' in the journal.
CREATE PROCEDURE [tenant].[PaperSignature_Record]
    @TenantId        INT,
    @ActorUserId     INT,
    @AdoptedPolicyId INT,
    @EmployeeId      INT,
    @SignedOn        DATE,
    @Culture         CHAR(2)       = NULL,
    @FileKey         NVARCHAR(400) = NULL,
    @FileName        NVARCHAR(200) = NULL,
    @ContentType     VARCHAR(100)  = NULL,
    @FileHash        BINARY(32)    = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AdoptedOn DATE, @JurisdictionCode CHAR(2), @TemplateCode VARCHAR(60);
    SELECT @AdoptedOn = ap.[AdoptedOn], @JurisdictionCode = tn.[JurisdictionCode], @TemplateCode = ISNULL(t.[TemplateCode], 'own')
    FROM [tenant].[fn_PoliciesInForce](@TenantId) f
    JOIN [tenant].[AdoptedPolicy] ap ON ap.[TenantId] = @TenantId AND ap.[AdoptedPolicyId] = f.[AdoptedPolicyId]
    JOIN [tenant].[Tenant] tn ON tn.[TenantId] = @TenantId
    LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = ap.[TemplateVersionId]
    LEFT JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
    WHERE f.[AdoptedPolicyId] = @AdoptedPolicyId;
    IF @AdoptedOn IS NULL
        THROW 50052, N'POLICY_NOT_IN_FORCE', 1;

    DECLARE @PreferredCulture CHAR(2) =
        (SELECT [PreferredCulture] FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [IsArchived] = 0);
    IF @PreferredCulture IS NULL
        THROW 50055, N'SIGNATURE_EMPLOYEE_INVALID', 1;
    IF @Culture IS NULL OR @Culture NOT IN ('en', 'fr')
        SET @Culture = @PreferredCulture;

    IF @SignedOn IS NULL OR @SignedOn < @AdoptedOn OR @SignedOn > [rules].[fn_Today]()
        THROW 50031, N'DATE_INVALID', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    BEGIN TRANSACTION;

    -- One at a time per employee, so a double click cannot record the same signature twice.
    DECLARE @Locked INT = (SELECT [EmployeeId] FROM [tenant].[Employee] WITH (UPDLOCK, ROWLOCK)
                           WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId);

    IF EXISTS (SELECT 1 FROM [tenant].[fn_SignaturesInForce](@TenantId)
               WHERE [AdoptedPolicyId] = @AdoptedPolicyId AND [EmployeeId] = @EmployeeId)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50056, N'ALREADY_SIGNED', 1;
    END;

    INSERT INTO [tenant].[PaperSignature]
        ([TenantId], [EmployeeId], [AdoptedPolicyId], [SignedOn], [Culture], [FileKey], [FileName], [ContentType], [FileHash], [RecordedByUserId])
    VALUES
        (@TenantId, @EmployeeId, @AdoptedPolicyId, @SignedOn, @Culture,
         @FileKey, CASE WHEN @FileKey IS NULL THEN NULL ELSE @FileName END, CASE WHEN @FileKey IS NULL THEN NULL ELSE @ContentType END,
         CASE WHEN @FileKey IS NULL THEN NULL ELSE @FileHash END, @ActorUserId);

    DECLARE @PaperSignatureId INT = CAST(SCOPE_IDENTITY() AS INT);

    EXEC [ops].[Usage_Count] @EventCode = 'ack.paper', @JurisdictionCode = @JurisdictionCode, @Detail = @TemplateCode;

    -- Roadmap #93: the journal entry, with the fingerprint of the record (scan fingerprint included).
    DECLARE @LogDetail NVARCHAR(400) =
        (SELECT CONCAT(ISNULL(t.[TemplateCode], 'own'), N' v' + v.[VersionLabel], N' ', @Culture)
         FROM [tenant].[AdoptedPolicy] ap
         LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = ap.[TemplateVersionId]
         LEFT JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
         WHERE ap.[TenantId] = @TenantId AND ap.[AdoptedPolicyId] = @AdoptedPolicyId);
    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'paper.recorded', @ActorUserId = @ActorUserId,
        @SubjectKind = 'adopted_policy', @SubjectId = @AdoptedPolicyId, @EmployeeId = @EmployeeId, @Detail = @LogDetail,
        @RecordKind = 'paper', @RecordId = @PaperSignatureId;

    COMMIT TRANSACTION;

    SELECT @PaperSignatureId AS [PaperSignatureId];
END;
