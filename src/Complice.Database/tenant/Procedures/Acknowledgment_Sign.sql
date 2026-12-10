-- An employee signs through their link. Inserts the acknowledgment (AD-7) and uses up the link.
-- Runs on a connection for the token's business. Errors: 50053 SIGNING_LINK_INVALID (unknown, used,
-- expired, for another business, or for a policy replaced by a newer adoption), 50023 NAME_REQUIRED.
CREATE PROCEDURE [tenant].[Acknowledgment_Sign]
    @TenantId     INT,
    @TokenHash    BINARY(32),
    @TypedName    NVARCHAR(200),
    @Culture      CHAR(2),
    @DocumentHash BINARY(32),
    @IpAddress    VARCHAR(45)   = NULL,
    @UserAgent    NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @TypedName = LTRIM(RTRIM(@TypedName));
    IF @TypedName IS NULL OR @TypedName = N''
        THROW 50023, N'NAME_REQUIRED', 1;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @SigningTokenId INT, @EmployeeId INT, @AdoptedPolicyId INT;

    BEGIN TRANSACTION;

    SELECT @SigningTokenId = [SigningTokenId], @EmployeeId = [EmployeeId], @AdoptedPolicyId = [AdoptedPolicyId]
    FROM [auth].[SigningToken] WITH (UPDLOCK, ROWLOCK)
    WHERE [TokenHash] = @TokenHash AND [TenantId] = @TenantId AND [UsedUtc] IS NULL AND [ExpiresUtc] > @Now;

    IF @SigningTokenId IS NULL OR NOT EXISTS
        (SELECT 1 FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [IsArchived] = 0)
       OR NOT EXISTS (SELECT 1 FROM [tenant].[fn_PoliciesInForce](@TenantId) WHERE [AdoptedPolicyId] = @AdoptedPolicyId)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50053, N'SIGNING_LINK_INVALID', 1;
    END;

    INSERT INTO [tenant].[Acknowledgment] ([TenantId], [EmployeeId], [AdoptedPolicyId], [SignedUtc], [TypedName], [Culture], [DocumentHash], [IpAddress], [UserAgent])
    VALUES (@TenantId, @EmployeeId, @AdoptedPolicyId, @Now, @TypedName, @Culture, @DocumentHash, @IpAddress, LEFT(@UserAgent, 500));

    UPDATE [auth].[SigningToken] SET [UsedUtc] = @Now WHERE [SigningTokenId] = @SigningTokenId;

    COMMIT TRANSACTION;
END;
