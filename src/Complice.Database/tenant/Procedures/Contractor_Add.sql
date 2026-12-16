-- Adds a subcontractor to a business (roadmap #101). Returns the new ContractorId.
-- Errors: 50140 SUBCONTRACTOR_NAME_REQUIRED, 50141 CONTRACTOR_NOT_FOUND (the business is unknown or archived),
-- 50060 PLAN_REQUIRED (subcontractor documents are a paid feature, like training records).
CREATE PROCEDURE [tenant].[Contractor_Add]
    @TenantId      INT,
    @ActorUserId   INT,
    @Name          NVARCHAR(200),
    @ContactEmail  NVARCHAR(256) = NULL,
    @AccountNumber NVARCHAR(40)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @Name = NULLIF(LTRIM(RTRIM(@Name)), N'');
    IF @Name IS NULL THROW 50140, N'SUBCONTRACTOR_NAME_REQUIRED', 1;
    IF NOT EXISTS (SELECT 1 FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [IsArchived] = 0)
        THROW 50141, N'CONTRACTOR_NOT_FOUND', 1;
    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    INSERT INTO [tenant].[Contractor] ([TenantId], [Name], [ContactEmail], [AccountNumber], [CreatedByUserId])
    VALUES (@TenantId, @Name, NULLIF(LTRIM(RTRIM(@ContactEmail)), N''), NULLIF(LTRIM(RTRIM(@AccountNumber)), N''), @ActorUserId);

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS [ContractorId];
END;
