-- One party initials one page of their copy of a contract (roadmap #102). The person initials first, through their
-- link; the employer initials when countersigning, after the person signed. Initialling a page again changes nothing
-- (the first record stays). Returns the page's InitialledUtc and Recorded (1 when recorded now).
-- Errors: 50161 CONTRACT_NOT_FOUND (unknown copy, archived contract or person), 50162 CONTRACT_PAGE_INVALID,
-- 50163 CONTRACT_NOT_YOUR_TURN (the employer before the person signed, or a party who already signed).
CREATE PROCEDURE [tenant].[ContractInitial_Record]
    @TenantId         INT,
    @ContractSignerId INT,
    @Party            VARCHAR(8),
    @EmployeeId       INT           = NULL,
    @UserId           INT           = NULL,
    @PageNumber       INT,
    @Method           VARCHAR(5),
    @InitialsText     NVARCHAR(12)  = NULL,
    @MarkFileKey      NVARCHAR(400) = NULL,
    @MarkHash         BINARY(32),
    @ContractTokenId  INT           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PageCount INT, @SignerEmployeeId INT;
    SELECT @PageCount = c.[PageCount], @SignerEmployeeId = s.[EmployeeId]
    FROM [tenant].[ContractSigner] s
    JOIN [tenant].[Contract] c ON c.[ContractId] = s.[ContractId] AND c.[TenantId] = @TenantId AND c.[ArchivedUtc] IS NULL
    JOIN [tenant].[Employee] e ON e.[EmployeeId] = s.[EmployeeId] AND e.[TenantId] = @TenantId AND e.[IsArchived] = 0
    WHERE s.[TenantId] = @TenantId AND s.[ContractSignerId] = @ContractSignerId;
    IF @PageCount IS NULL OR (@Party = 'employee' AND ISNULL(@EmployeeId, -1) <> @SignerEmployeeId)
        THROW 50161, N'CONTRACT_NOT_FOUND', 1;

    IF @PageNumber IS NULL OR @PageNumber < 1 OR @PageNumber > @PageCount
        THROW 50162, N'CONTRACT_PAGE_INVALID', 1;

    IF EXISTS (SELECT 1 FROM [tenant].[ContractSignature] WHERE [ContractSignerId] = @ContractSignerId AND [Party] = @Party)
       OR (@Party = 'employer' AND NOT EXISTS (SELECT 1 FROM [tenant].[ContractSignature]
                                               WHERE [ContractSignerId] = @ContractSignerId AND [Party] = 'employee'))
        THROW 50163, N'CONTRACT_NOT_YOUR_TURN', 1;

    DECLARE @Existing DATETIME2(0) = (SELECT [InitialledUtc] FROM [tenant].[ContractInitial]
                                      WHERE [ContractSignerId] = @ContractSignerId AND [Party] = @Party AND [PageNumber] = @PageNumber);
    IF @Existing IS NOT NULL
    BEGIN
        SELECT @Existing AS [InitialledUtc], CAST(0 AS BIT) AS [Recorded];
        RETURN;
    END;

    BEGIN TRANSACTION;

    INSERT INTO [tenant].[ContractInitial]
        ([TenantId], [ContractSignerId], [Party], [EmployeeId], [UserId], [PageNumber], [Method], [InitialsText], [MarkFileKey], [MarkHash], [ContractTokenId])
    VALUES
        (@TenantId, @ContractSignerId, @Party, CASE WHEN @Party = 'employee' THEN @EmployeeId END, CASE WHEN @Party = 'employer' THEN @UserId END,
         @PageNumber, @Method, CASE WHEN @Method = 'typed' THEN @InitialsText END, CASE WHEN @Method = 'drawn' THEN @MarkFileKey END,
         @MarkHash, CASE WHEN @Party = 'employee' THEN @ContractTokenId END);
    DECLARE @Id INT = CAST(SCOPE_IDENTITY() AS INT);

    DECLARE @Detail NVARCHAR(400) = CONCAT(N'page ', @PageNumber, N'/', @PageCount, N' ', @Party, N' ', @Method);
    DECLARE @ActorEmployeeId INT = CASE WHEN @Party = 'employee' THEN @EmployeeId END;
    DECLARE @ActorUserId INT = CASE WHEN @Party = 'employer' THEN @UserId END;
    DECLARE @ContractId INT = (SELECT [ContractId] FROM [tenant].[ContractSigner] WHERE [ContractSignerId] = @ContractSignerId);
    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'contract.initialled', @ActorUserId = @ActorUserId,
        @ActorEmployeeId = @ActorEmployeeId, @SubjectKind = 'contract', @SubjectId = @ContractId, @EmployeeId = @SignerEmployeeId,
        @Detail = @Detail, @RecordKind = 'contract_initial', @RecordId = @Id;

    COMMIT TRANSACTION;

    SELECT [InitialledUtc], CAST(1 AS BIT) AS [Recorded] FROM [tenant].[ContractInitial] WHERE [ContractInitialId] = @Id;
END;
