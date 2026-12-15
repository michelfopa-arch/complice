-- Records one person's combined sign-off sheet (roadmap #87, staff without email): one tenant.PaperSignature row per
-- policy initialled, all with the same SheetId and the same scan (@FileKey, already saved by the app). All or nothing:
-- the same checks as tenant.PaperSignature_Record for every policy, and nothing is inserted when one fails.
-- @AdoptedPolicyIdsJson: [12, 15, 17], the policies as the form showed them. A policy adopted again since (new id)
-- is no longer in force: the sheet named another version, so the whole sheet is refused (50052).
-- @Culture: the language of the text the employee read; anything else means the employee's preferred language.
-- @FileHash (roadmap #93): SHA-256 of the scan as uploaded. Writes one 'paper.recorded' journal entry per policy.
-- Returns the SheetId and the number of rows inserted.
-- Errors: 50052 POLICY_NOT_IN_FORCE (no policy given, or one not in force), 50055 SIGNATURE_EMPLOYEE_INVALID,
-- 50031 DATE_INVALID (before a policy was adopted, or in the future), 50056 ALREADY_SIGNED (a signature already
-- counts for one of them; names no policy, the page reloads the list), 50060 PLAN_REQUIRED.
CREATE PROCEDURE [tenant].[PaperSignature_RecordSheet]
    @TenantId             INT,
    @ActorUserId          INT,
    @EmployeeId           INT,
    @SignedOn             DATE,
    @Culture              CHAR(2)       = NULL,
    @AdoptedPolicyIdsJson NVARCHAR(MAX),
    @FileKey              NVARCHAR(400) = NULL,
    @FileName             NVARCHAR(200) = NULL,
    @ContentType          VARCHAR(100)  = NULL,
    @FileHash             BINARY(32)    = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Asked TABLE ([AdoptedPolicyId] INT PRIMARY KEY);
    INSERT INTO @Asked
    SELECT DISTINCT TRY_CAST([value] AS INT) FROM OPENJSON(ISNULL(@AdoptedPolicyIdsJson, N'[]'))
    WHERE TRY_CAST([value] AS INT) IS NOT NULL;

    -- Every policy asked must be in force for this business (ids of another business are not in its list).
    DECLARE @Policy TABLE ([AdoptedPolicyId] INT PRIMARY KEY, [AdoptedOn] DATE, [TemplateCode] VARCHAR(60));
    INSERT INTO @Policy
    SELECT f.[AdoptedPolicyId], ap.[AdoptedOn], ISNULL(t.[TemplateCode], 'own')
    FROM @Asked a
    JOIN [tenant].[fn_PoliciesInForce](@TenantId) f ON f.[AdoptedPolicyId] = a.[AdoptedPolicyId]
    JOIN [tenant].[AdoptedPolicy] ap ON ap.[TenantId] = @TenantId AND ap.[AdoptedPolicyId] = f.[AdoptedPolicyId]
    LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = ap.[TemplateVersionId]
    LEFT JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId];
    IF NOT EXISTS (SELECT 1 FROM @Asked) OR (SELECT COUNT(*) FROM @Policy) <> (SELECT COUNT(*) FROM @Asked)
        THROW 50052, N'POLICY_NOT_IN_FORCE', 1;

    DECLARE @PreferredCulture CHAR(2) =
        (SELECT [PreferredCulture] FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [IsArchived] = 0);
    IF @PreferredCulture IS NULL
        THROW 50055, N'SIGNATURE_EMPLOYEE_INVALID', 1;
    IF @Culture IS NULL OR @Culture NOT IN ('en', 'fr')
        SET @Culture = @PreferredCulture;

    IF @SignedOn IS NULL OR @SignedOn < (SELECT MAX([AdoptedOn]) FROM @Policy) OR @SignedOn > [rules].[fn_Today]()
        THROW 50031, N'DATE_INVALID', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    DECLARE @SheetId UNIQUEIDENTIFIER = NEWID();
    DECLARE @JurisdictionCode CHAR(2) = (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId);

    BEGIN TRANSACTION;

    -- One at a time per employee, as tenant.PaperSignature_Record: a double click cannot record the sheet twice.
    DECLARE @Locked INT = (SELECT [EmployeeId] FROM [tenant].[Employee] WITH (UPDLOCK, ROWLOCK)
                           WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId);

    IF EXISTS (SELECT 1 FROM [tenant].[fn_SignaturesInForce](@TenantId) s
               JOIN @Policy p ON p.[AdoptedPolicyId] = s.[AdoptedPolicyId]
               WHERE s.[EmployeeId] = @EmployeeId)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50056, N'ALREADY_SIGNED', 1;
    END;

    INSERT INTO [tenant].[PaperSignature]
        ([TenantId], [EmployeeId], [AdoptedPolicyId], [SignedOn], [Culture], [FileKey], [FileName], [ContentType], [FileHash], [RecordedByUserId], [SheetId])
    SELECT @TenantId, @EmployeeId, [AdoptedPolicyId], @SignedOn, @Culture,
           @FileKey, CASE WHEN @FileKey IS NULL THEN NULL ELSE @FileName END, CASE WHEN @FileKey IS NULL THEN NULL ELSE @ContentType END,
           CASE WHEN @FileKey IS NULL THEN NULL ELSE @FileHash END, @ActorUserId, @SheetId
    FROM @Policy;

    DECLARE @Recorded INT = @@ROWCOUNT;

    -- Counted per policy, as a paper signature of one policy is.
    DECLARE @TemplateCode VARCHAR(60);
    DECLARE codes CURSOR LOCAL FAST_FORWARD FOR SELECT [TemplateCode] FROM @Policy;
    OPEN codes;
    FETCH NEXT FROM codes INTO @TemplateCode;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        EXEC [ops].[Usage_Count] @EventCode = 'ack.paper', @JurisdictionCode = @JurisdictionCode, @Detail = @TemplateCode;
        FETCH NEXT FROM codes INTO @TemplateCode;
    END;
    CLOSE codes;
    DEALLOCATE codes;

    -- Roadmap #93: one journal entry per policy recorded, in the order of the records.
    DECLARE @PaperSignatureId INT, @AdoptedPolicyId INT, @LogDetail NVARCHAR(400);
    DECLARE records CURSOR LOCAL FAST_FORWARD FOR
        SELECT ps.[PaperSignatureId], ps.[AdoptedPolicyId], CONCAT(p.[TemplateCode], N' v' + v.[VersionLabel], N' ', @Culture)
        FROM [tenant].[PaperSignature] ps
        JOIN @Policy p ON p.[AdoptedPolicyId] = ps.[AdoptedPolicyId]
        JOIN [tenant].[AdoptedPolicy] ap ON ap.[TenantId] = @TenantId AND ap.[AdoptedPolicyId] = ps.[AdoptedPolicyId]
        LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = ap.[TemplateVersionId]
        WHERE ps.[TenantId] = @TenantId AND ps.[SheetId] = @SheetId
        ORDER BY ps.[PaperSignatureId];
    OPEN records;
    FETCH NEXT FROM records INTO @PaperSignatureId, @AdoptedPolicyId, @LogDetail;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'paper.recorded', @ActorUserId = @ActorUserId,
            @SubjectKind = 'adopted_policy', @SubjectId = @AdoptedPolicyId, @EmployeeId = @EmployeeId, @Detail = @LogDetail,
            @RecordKind = 'paper', @RecordId = @PaperSignatureId;
        FETCH NEXT FROM records INTO @PaperSignatureId, @AdoptedPolicyId, @LogDetail;
    END;
    CLOSE records;
    DEALLOCATE records;

    COMMIT TRANSACTION;

    SELECT @SheetId AS [SheetId], @Recorded AS [Recorded];
END;
