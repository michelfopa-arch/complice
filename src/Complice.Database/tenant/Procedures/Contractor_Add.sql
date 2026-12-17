-- Adds a subcontractor to a business (roadmap #101). Returns the new ContractorId.
-- Errors: 50140 SUBCONTRACTOR_NAME_REQUIRED, 50141 CONTRACTOR_NOT_FOUND (the business is unknown or archived),
-- 50060 PLAN_REQUIRED (subcontractor documents are a paid feature, like training records).
-- @ShownUtc (quality round 5): when the form was shown. A subcontractor of this business with the same name, address
-- and number added since then is the same form sent twice (a double click, a second tab): its id is returned and
-- nothing is added. The two clicks run one after the other (an application lock), so the second sees the first's row.
-- NULL: no guard.
CREATE PROCEDURE [tenant].[Contractor_Add]
    @TenantId      INT,
    @ActorUserId   INT,
    @Name          NVARCHAR(200),
    @ContactEmail  NVARCHAR(256) = NULL,
    @AccountNumber NVARCHAR(40)  = NULL,
    @ShownUtc      DATETIME2(0)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Name = NULLIF(LTRIM(RTRIM(@Name)), N'');
    SET @ContactEmail = NULLIF(LTRIM(RTRIM(@ContactEmail)), N'');
    SET @AccountNumber = NULLIF(LTRIM(RTRIM(@AccountNumber)), N'');
    IF @Name IS NULL THROW 50140, N'SUBCONTRACTOR_NAME_REQUIRED', 1;
    IF NOT EXISTS (SELECT 1 FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [IsArchived] = 0)
        THROW 50141, N'CONTRACTOR_NOT_FOUND', 1;
    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    BEGIN TRANSACTION;

    IF @ShownUtc IS NOT NULL
    BEGIN
        DECLARE @LockName NVARCHAR(255) = CONCAT(N'tenant.Contractor_Add:', @TenantId);
        EXEC sp_getapplock @Resource = @LockName, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
        DECLARE @Same INT = (SELECT TOP (1) [ContractorId] FROM [tenant].[Contractor]
                             WHERE [TenantId] = @TenantId AND [Name] = @Name AND [RemovedUtc] IS NULL
                               AND ([ContactEmail] = @ContactEmail OR ([ContactEmail] IS NULL AND @ContactEmail IS NULL))
                               AND ([AccountNumber] = @AccountNumber OR ([AccountNumber] IS NULL AND @AccountNumber IS NULL))
                               AND [CreatedUtc] >= @ShownUtc
                             ORDER BY [ContractorId] DESC);
        IF @Same IS NOT NULL
        BEGIN
            COMMIT TRANSACTION;
            SELECT @Same AS [ContractorId];
            RETURN;
        END;
    END;

    INSERT INTO [tenant].[Contractor] ([TenantId], [Name], [ContactEmail], [AccountNumber], [CreatedByUserId])
    VALUES (@TenantId, @Name, @ContactEmail, @AccountNumber, @ActorUserId);
    DECLARE @Id INT = CAST(SCOPE_IDENTITY() AS INT);

    COMMIT TRANSACTION;

    SELECT @Id AS [ContractorId];
END;
