-- Records a subcontractor's official document (roadmap #101). Returns the new ContractorDocumentId and whether it
-- replaced an earlier document of the same kind (Replaced). Writes one journal entry, 'contractor.document_added' or
-- 'contractor.document_replaced' (an earlier one of the same kind is still on file; it stays as history), with the
-- kind, the name and the dates as Detail. @ExpiresOn NULL: no expiry (the app fills the WSIB default itself).
-- @Label: the owner's short name for an 'other' document (required there, ignored for the other kinds); an 'other'
-- document replaces only an earlier one of the same name. rq_attestation is Québec only (roadmap #104).
-- Errors: 50141 CONTRACTOR_NOT_FOUND, 50142 DOCUMENT_INVALID (a kind of another province, or 'other' with no name), 50143 OBTAINED_DATE_INVALID,
-- 50144 EXPIRY_INVALID, 50060 PLAN_REQUIRED.
-- @ShownUtc (quality round 5): when the form was shown. The same document (same subcontractor, kind, name, dates and
-- file name) recorded since then is the same form sent twice (a double click): its id is returned with Duplicate = 1
-- and nothing is added (the app deletes the second copy of the file). The two clicks run one after the other (an
-- application lock), so the second sees the first's row. NULL: no guard.
CREATE PROCEDURE [tenant].[ContractorDocument_Add]
    @TenantId        INT,
    @ActorUserId     INT,
    @ContractorId INT,
    @DocTypeCode    VARCHAR(30),
    @ObtainedOn      DATE,
    @ExpiresOn       DATE          = NULL,
    @FileKey         NVARCHAR(400) = NULL,
    @FileName        NVARCHAR(200) = NULL,
    @ContentType     VARCHAR(100)  = NULL,
    @Label           NVARCHAR(100) = NULL,
    @ShownUtc        DATETIME2(0)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Jurisdiction CHAR(2) = (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [IsArchived] = 0);
    IF @Jurisdiction IS NULL OR NOT EXISTS (SELECT 1 FROM [tenant].[Contractor]
                                            WHERE [TenantId] = @TenantId AND [ContractorId] = @ContractorId AND [RemovedUtc] IS NULL)
        THROW 50141, N'CONTRACTOR_NOT_FOUND', 1;
    SET @Label = CASE WHEN @DocTypeCode = 'other' THEN NULLIF(LTRIM(RTRIM(@Label)), N'') END;
    IF NOT ((@Jurisdiction = 'QC' AND @DocTypeCode IN ('cnesst_attestation', 'rq_attestation'))
         OR (@Jurisdiction = 'ON' AND @DocTypeCode = 'wsib_clearance')
         OR @DocTypeCode IN ('liability_insurance', 'licence')
         OR (@DocTypeCode = 'other' AND @Label IS NOT NULL))
        THROW 50142, N'DOCUMENT_INVALID', 1;
    IF @ObtainedOn IS NULL OR @ObtainedOn > [rules].[fn_Today]() OR @ObtainedOn < '1980-01-01'
        THROW 50143, N'OBTAINED_DATE_INVALID', 1;
    IF @ExpiresOn IS NOT NULL AND @ExpiresOn <= @ObtainedOn
        THROW 50144, N'EXPIRY_INVALID', 1;
    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    BEGIN TRANSACTION;

    IF @ShownUtc IS NOT NULL
    BEGIN
        DECLARE @LockName NVARCHAR(255) = CONCAT(N'tenant.ContractorDocument_Add:', @TenantId);
        EXEC sp_getapplock @Resource = @LockName, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
        DECLARE @Same INT = (SELECT TOP (1) [ContractorDocumentId] FROM [tenant].[ContractorDocument]
                             WHERE [TenantId] = @TenantId AND [ContractorId] = @ContractorId AND [DocTypeCode] = @DocTypeCode
                               AND ([Label] = @Label OR ([Label] IS NULL AND @Label IS NULL))
                               AND [ObtainedOn] = @ObtainedOn
                               AND ([ExpiresOn] = @ExpiresOn OR ([ExpiresOn] IS NULL AND @ExpiresOn IS NULL))
                               AND (([FileKey] IS NULL AND @FileKey IS NULL) OR [FileName] = @FileName)
                               AND [RemovedUtc] IS NULL AND [RecordedUtc] >= @ShownUtc
                             ORDER BY [ContractorDocumentId] DESC);
        IF @Same IS NOT NULL
        BEGIN
            -- Answered as the first click was: "replaced" when an earlier one of the same kind is on file.
            DECLARE @SameReplaced BIT = CASE WHEN EXISTS (
                SELECT 1 FROM [tenant].[ContractorDocument]
                WHERE [TenantId] = @TenantId AND [ContractorId] = @ContractorId AND [DocTypeCode] = @DocTypeCode
                  AND ([Label] = @Label OR ([Label] IS NULL AND @Label IS NULL)) AND [RemovedUtc] IS NULL
                  AND [ContractorDocumentId] < @Same)
                THEN 1 ELSE 0 END;
            COMMIT TRANSACTION;
            SELECT @Same AS [ContractorDocumentId], @SameReplaced AS [Replaced], CAST(1 AS BIT) AS [Duplicate];
            RETURN;
        END;
    END;

    DECLARE @Replaced BIT = CASE WHEN EXISTS (
        SELECT 1 FROM [tenant].[ContractorDocument] WITH (UPDLOCK, HOLDLOCK)
        WHERE [TenantId] = @TenantId AND [ContractorId] = @ContractorId AND [DocTypeCode] = @DocTypeCode
          AND ([Label] = @Label OR ([Label] IS NULL AND @Label IS NULL)) AND [RemovedUtc] IS NULL)
        THEN 1 ELSE 0 END;

    INSERT INTO [tenant].[ContractorDocument]
        ([TenantId], [ContractorId], [DocTypeCode], [ObtainedOn], [ExpiresOn], [FileKey], [FileName], [ContentType], [RecordedByUserId], [Label])
    VALUES
        (@TenantId, @ContractorId, @DocTypeCode, @ObtainedOn, @ExpiresOn,
         @FileKey, CASE WHEN @FileKey IS NULL THEN NULL ELSE @FileName END, CASE WHEN @FileKey IS NULL THEN NULL ELSE @ContentType END,
         @ActorUserId, @Label);
    DECLARE @Id INT = CAST(SCOPE_IDENTITY() AS INT);

    EXEC [tenant].[ContractorReminder_Sync] @TenantId = @TenantId, @ContractorId = @ContractorId;

    DECLARE @Action VARCHAR(40) = CASE WHEN @Replaced = 1 THEN 'contractor.document_replaced' ELSE 'contractor.document_added' END;
    DECLARE @Detail NVARCHAR(400) = CONCAT_WS(N' ', @DocTypeCode, @Label, CONVERT(NVARCHAR(10), @ObtainedOn, 23), CONVERT(NVARCHAR(10), @ExpiresOn, 23));
    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = @Action, @ActorUserId = @ActorUserId,
        @SubjectKind = 'contractor_document', @SubjectId = @Id, @Detail = @Detail;

    COMMIT TRANSACTION;

    SELECT @Id AS [ContractorDocumentId], @Replaced AS [Replaced], CAST(0 AS BIT) AS [Duplicate];
END;
