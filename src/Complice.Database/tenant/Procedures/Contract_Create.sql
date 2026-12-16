-- Records a contract the owner uploaded (roadmap #102) and the people who must sign it, each with their own copy.
-- The file is already in the file store (@FileKey) and checked by the app (a PDF, not encrypted, at most 10 MB and
-- 50 pages); @FileHash is the SHA-256 of its bytes as uploaded. @EmployeeIdsJson: [12, 15] (active employees of this
-- business; others are ignored). Returns the ContractId.
-- Errors: 50160 CONTRACT_SIGNERS_INVALID (no active employee chosen), 50161 CONTRACT_NOT_FOUND (title missing or the
-- business archived), 50060 PLAN_REQUIRED (a paid plan or the trial).
CREATE PROCEDURE [tenant].[Contract_Create]
    @TenantId        INT,
    @ActorUserId     INT,
    @Title           NVARCHAR(200),
    @Description     NVARCHAR(1000) = NULL,
    @FileKey         NVARCHAR(400),
    @FileName        NVARCHAR(200),
    @FileSize        INT,
    @PageCount       INT,
    @FileHash        BINARY(32),
    @EmployeeIdsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT @Title = NULLIF(LTRIM(RTRIM(@Title)), N''), @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    IF @Title IS NULL OR NOT EXISTS (SELECT 1 FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [IsArchived] = 0)
        THROW 50161, N'CONTRACT_NOT_FOUND', 1;

    DECLARE @Signers TABLE ([EmployeeId] INT PRIMARY KEY);
    INSERT INTO @Signers
    SELECT DISTINCT e.[EmployeeId]
    FROM OPENJSON(@EmployeeIdsJson) WITH ([EmployeeId] INT '$') j
    JOIN [tenant].[Employee] e ON e.[EmployeeId] = j.[EmployeeId] AND e.[TenantId] = @TenantId AND e.[IsArchived] = 0;
    IF NOT EXISTS (SELECT 1 FROM @Signers)
        THROW 50160, N'CONTRACT_SIGNERS_INVALID', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    BEGIN TRANSACTION;

    INSERT INTO [tenant].[Contract] ([TenantId], [Title], [Description], [FileKey], [FileName], [FileSize], [PageCount], [FileHash], [CreatedByUserId])
    VALUES (@TenantId, @Title, @Description, @FileKey, @FileName, @FileSize, @PageCount, @FileHash, @ActorUserId);
    DECLARE @ContractId INT = CAST(SCOPE_IDENTITY() AS INT);

    INSERT INTO [tenant].[ContractSigner] ([TenantId], [ContractId], [EmployeeId], [AddedByUserId])
    SELECT @TenantId, @ContractId, [EmployeeId], @ActorUserId FROM @Signers;

    DECLARE @Detail NVARCHAR(400) = CONCAT(N'pages ', @PageCount, N' signers ', (SELECT COUNT(*) FROM @Signers));
    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'contract.uploaded', @ActorUserId = @ActorUserId,
        @SubjectKind = 'contract', @SubjectId = @ContractId, @Detail = @Detail, @RecordKind = 'contract', @RecordId = @ContractId;

    COMMIT TRANSACTION;

    SELECT @ContractId AS [ContractId];
END;
