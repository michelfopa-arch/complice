-- Keeps the signed copy of one person's contract once every party signed (roadmap #102): the original with the
-- initials stamped on each page and the signature page appended, built by the app (@SignedFileKey, already in the file
-- store) and its SHA-256 (@SignedFileHash), written in the journal. Done once: returns 1 when kept now, 0 when the
-- copy was already kept or a party has not signed.
CREATE PROCEDURE [tenant].[ContractSigner_Complete]
    @TenantId         INT,
    @ContractSignerId INT,
    @SignedFileKey    NVARCHAR(400),
    @SignedFileHash   BINARY(32),
    @ActorUserId      INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE s SET [SignedFileKey] = @SignedFileKey, [SignedFileHash] = @SignedFileHash, [CompletedUtc] = SYSUTCDATETIME()
    FROM [tenant].[ContractSigner] s
    WHERE s.[TenantId] = @TenantId AND s.[ContractSignerId] = @ContractSignerId AND s.[CompletedUtc] IS NULL
      AND (SELECT COUNT(*) FROM [tenant].[ContractSignature] g WHERE g.[ContractSignerId] = s.[ContractSignerId]) = 2;
    DECLARE @Done INT = @@ROWCOUNT;

    IF @Done = 1
    BEGIN
        DECLARE @ContractId INT, @EmployeeId INT;
        SELECT @ContractId = [ContractId], @EmployeeId = [EmployeeId] FROM [tenant].[ContractSigner] WHERE [ContractSignerId] = @ContractSignerId;
        DECLARE @Detail NVARCHAR(400) = LOWER(CONVERT(NVARCHAR(64), @SignedFileHash, 2));
        DECLARE @Kind VARCHAR(10) = CASE WHEN @ActorUserId IS NULL THEN 'system' END;
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'contract.completed', @ActorUserId = @ActorUserId, @ActorKind = @Kind,
            @SubjectKind = 'contract', @SubjectId = @ContractId, @EmployeeId = @EmployeeId, @Detail = @Detail;
    END;

    COMMIT TRANSACTION;

    SELECT @Done AS [Completed];
END;
