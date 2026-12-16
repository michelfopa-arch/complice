-- Creates one person's link to sign their copy of a contract without emailing it (roadmap #102), for staff without an
-- email address: the owner copies it into a text message or shows it as a QR code (Channel 'shown', as for policies).
-- Earlier links keep working. Returns the link's ExpiresUtc.
-- Errors: 50161 CONTRACT_NOT_FOUND (unknown or archived contract, or the person archived), 50166 CONTRACT_ALREADY_SIGNED,
-- 50060 PLAN_REQUIRED.
CREATE PROCEDURE [tenant].[ContractLink_Create]
    @TenantId         INT,
    @ActorUserId      INT,
    @ContractSignerId INT,
    @TokenHash        BINARY(32),
    @ValidDays        INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EmployeeId INT, @ContractId INT;
    SELECT @EmployeeId = s.[EmployeeId], @ContractId = s.[ContractId]
    FROM [tenant].[ContractSigner] s
    JOIN [tenant].[Contract] c ON c.[ContractId] = s.[ContractId] AND c.[TenantId] = @TenantId AND c.[ArchivedUtc] IS NULL
    JOIN [tenant].[Employee] e ON e.[EmployeeId] = s.[EmployeeId] AND e.[TenantId] = @TenantId AND e.[IsArchived] = 0
    WHERE s.[TenantId] = @TenantId AND s.[ContractSignerId] = @ContractSignerId;
    IF @EmployeeId IS NULL
        THROW 50161, N'CONTRACT_NOT_FOUND', 1;

    IF EXISTS (SELECT 1 FROM [tenant].[ContractSignature] WHERE [ContractSignerId] = @ContractSignerId AND [Party] = 'employee')
        THROW 50166, N'CONTRACT_ALREADY_SIGNED', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    DECLARE @ExpiresUtc DATETIME2(0) = DATEADD(DAY, @ValidDays, SYSUTCDATETIME());

    BEGIN TRANSACTION;

    INSERT INTO [auth].[ContractToken] ([TokenHash], [TenantId], [ContractSignerId], [EmployeeId], [ExpiresUtc], [CreatedByUserId], [Channel])
    VALUES (@TokenHash, @TenantId, @ContractSignerId, @EmployeeId, @ExpiresUtc, @ActorUserId, 'shown');

    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'contract.sent', @ActorUserId = @ActorUserId,
        @SubjectKind = 'contract', @SubjectId = @ContractId, @EmployeeId = @EmployeeId, @Detail = N'shown';

    COMMIT TRANSACTION;

    SELECT @ExpiresUtc AS [ExpiresUtc];
END;
