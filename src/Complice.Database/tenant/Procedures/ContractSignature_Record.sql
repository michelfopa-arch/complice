-- One party signs their copy of a contract (roadmap #102): the person through their link, then the employer
-- (countersignature, a signed-in user). Every page must be initialled by that party first, and @DocumentHash must be
-- the original file's fingerprint (the file the page showed). The person's link is then used. Returns the
-- ContractSignatureId.
-- Errors: 50161 CONTRACT_NOT_FOUND, 50163 CONTRACT_NOT_YOUR_TURN (the employer before the person), 50164
-- CONTRACT_PAGES_NOT_INITIALLED, 50165 CONTRACT_FILE_CHANGED, 50166 CONTRACT_ALREADY_SIGNED, 50167 CONTRACT_NAME_REQUIRED.
CREATE PROCEDURE [tenant].[ContractSignature_Record]
    @TenantId         INT,
    @ContractSignerId INT,
    @Party            VARCHAR(8),
    @EmployeeId       INT           = NULL,
    @UserId           INT           = NULL,
    @TypedName        NVARCHAR(200),
    @Culture          CHAR(2),
    @DocumentHash     BINARY(32),
    @Method           VARCHAR(5),
    @MarkFileKey      NVARCHAR(400) = NULL,
    @MarkHash         BINARY(32)    = NULL,
    @IpAddress        VARCHAR(45)   = NULL,
    @UserAgent        NVARCHAR(500) = NULL,
    @ContractTokenId  INT           = NULL,
    @EmployerSignedIn BIT           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @TypedName = NULLIF(LTRIM(RTRIM(@TypedName)), N'');

    DECLARE @PageCount INT, @SignerEmployeeId INT, @FileHash BINARY(32), @ContractId INT;
    SELECT @PageCount = c.[PageCount], @SignerEmployeeId = s.[EmployeeId], @FileHash = c.[FileHash], @ContractId = c.[ContractId]
    FROM [tenant].[ContractSigner] s
    JOIN [tenant].[Contract] c ON c.[ContractId] = s.[ContractId] AND c.[TenantId] = @TenantId AND c.[ArchivedUtc] IS NULL
    JOIN [tenant].[Employee] e ON e.[EmployeeId] = s.[EmployeeId] AND e.[TenantId] = @TenantId AND e.[IsArchived] = 0
    WHERE s.[TenantId] = @TenantId AND s.[ContractSignerId] = @ContractSignerId;
    IF @PageCount IS NULL OR @Party NOT IN ('employee', 'employer')
       OR (@Party = 'employee' AND ISNULL(@EmployeeId, -1) <> @SignerEmployeeId) OR (@Party = 'employer' AND @UserId IS NULL)
        THROW 50161, N'CONTRACT_NOT_FOUND', 1;

    IF EXISTS (SELECT 1 FROM [tenant].[ContractSignature] WHERE [ContractSignerId] = @ContractSignerId AND [Party] = @Party)
        THROW 50166, N'CONTRACT_ALREADY_SIGNED', 1;
    IF @Party = 'employer' AND NOT EXISTS (SELECT 1 FROM [tenant].[ContractSignature] WHERE [ContractSignerId] = @ContractSignerId AND [Party] = 'employee')
        THROW 50163, N'CONTRACT_NOT_YOUR_TURN', 1;
    IF @DocumentHash IS NULL OR @DocumentHash <> @FileHash
        THROW 50165, N'CONTRACT_FILE_CHANGED', 1;
    IF (SELECT COUNT(*) FROM [tenant].[ContractInitial] WHERE [ContractSignerId] = @ContractSignerId AND [Party] = @Party) < @PageCount
        THROW 50164, N'CONTRACT_PAGES_NOT_INITIALLED', 1;
    IF @TypedName IS NULL
        THROW 50167, N'CONTRACT_NAME_REQUIRED', 1;

    BEGIN TRANSACTION;

    INSERT INTO [tenant].[ContractSignature]
        ([TenantId], [ContractSignerId], [Party], [EmployeeId], [UserId], [TypedName], [NameEntry], [Culture], [DocumentHash], [Method],
         [MarkFileKey], [MarkHash], [IpAddress], [UserAgent], [ContractTokenId])
    VALUES
        (@TenantId, @ContractSignerId, @Party, CASE WHEN @Party = 'employee' THEN @EmployeeId END, CASE WHEN @Party = 'employer' THEN @UserId END,
         LEFT(@TypedName, 200), 'typed', @Culture, @DocumentHash, @Method,
         CASE WHEN @Method = 'drawn' THEN @MarkFileKey END, CASE WHEN @Method = 'drawn' THEN @MarkHash END,
         @IpAddress, LEFT(@UserAgent, 500), CASE WHEN @Party = 'employee' THEN @ContractTokenId END);
    DECLARE @Id INT = CAST(SCOPE_IDENTITY() AS INT);

    IF @Party = 'employee' AND @ContractTokenId IS NOT NULL
        UPDATE [auth].[ContractToken] SET [UsedUtc] = SYSUTCDATETIME()
        WHERE [ContractTokenId] = @ContractTokenId AND [TenantId] = @TenantId AND [UsedUtc] IS NULL;

    DECLARE @Action VARCHAR(40) = CASE @Party WHEN 'employee' THEN 'contract.signed' ELSE 'contract.countersigned' END;
    DECLARE @ActorEmployeeId INT = CASE WHEN @Party = 'employee' THEN @EmployeeId END;
    DECLARE @ActorUserId INT = CASE WHEN @Party = 'employer' THEN @UserId END;
    DECLARE @SignedIn BIT = CASE WHEN @Party = 'employee' THEN @EmployerSignedIn END;
    DECLARE @Detail NVARCHAR(400) = CONCAT(@Method, N' ', @Culture);
    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = @Action, @ActorUserId = @ActorUserId,
        @ActorEmployeeId = @ActorEmployeeId, @SubjectKind = 'contract', @SubjectId = @ContractId, @EmployeeId = @SignerEmployeeId,
        @Detail = @Detail, @RecordKind = 'contract_signature', @RecordId = @Id, @EmployerSignedIn = @SignedIn;

    COMMIT TRANSACTION;

    SELECT @Id AS [ContractSignatureId];
END;
