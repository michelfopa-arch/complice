-- Emails a new employee their pack in one message: the link to the employment standards poster (Ontario) or to
-- workers' rights (Québec), and a
-- signing link for each policy in force they have not signed (AD-9). Records 'pack_sent' for today, and
-- 'esa_poster' too for an Ontario business (the Québec pack links to the CNESST page on workers' rights, which
-- is not a required step). @LinksJson: [{"adoptedPolicyId":1,"tokenHash":"<64 hex>"}], the tokens behind the links in the
-- email. Links for policies no longer in force or already signed are skipped; earlier unused links of the
-- same employee and policy stop working. Returns the number of signing links created.
-- Errors: 50073 NEW_HIRE_INVALID (unknown or archived employee, or no email), 50060 PLAN_REQUIRED.
CREATE PROCEDURE [tenant].[NewHirePack_Send]
    @TenantId    INT,
    @ActorUserId INT,
    @EmployeeId  INT,
    @Subject     NVARCHAR(400),
    @HtmlBody    NVARCHAR(MAX),
    @TextBody    NVARCHAR(MAX),
    @LinksJson   NVARCHAR(MAX),
    @ValidDays   INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Email NVARCHAR(256) =
        (SELECT [Email] FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [IsArchived] = 0);
    IF @Email IS NULL
        THROW 50073, N'NEW_HIRE_INVALID', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    DECLARE @Link TABLE ([AdoptedPolicyId] INT PRIMARY KEY, [TokenHash] BINARY(32));
    INSERT INTO @Link
    SELECT l.[adoptedPolicyId], CONVERT(BINARY(32), l.[tokenHash], 2)
    FROM OPENJSON(@LinksJson) WITH ([adoptedPolicyId] INT, [tokenHash] CHAR(64)) l
    JOIN [tenant].[fn_PoliciesInForce](@TenantId) f ON f.[AdoptedPolicyId] = l.[adoptedPolicyId]
    WHERE NOT EXISTS (SELECT 1 FROM [tenant].[fn_SignaturesInForce](@TenantId) k
                      WHERE k.[EmployeeId] = @EmployeeId AND k.[AdoptedPolicyId] = l.[adoptedPolicyId]);

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @Today DATE = [rules].[fn_Today]();

    BEGIN TRANSACTION;

    UPDATE s SET [ExpiresUtc] = DATEADD(SECOND, -1, @Now)
    FROM [auth].[SigningToken] s
    JOIN @Link l ON l.[AdoptedPolicyId] = s.[AdoptedPolicyId]
    WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = @EmployeeId AND s.[UsedUtc] IS NULL AND s.[ExpiresUtc] > @Now;

    INSERT INTO [auth].[SigningToken] ([TokenHash], [TenantId], [EmployeeId], [AdoptedPolicyId], [ExpiresUtc], [CreatedByUserId])
    SELECT [TokenHash], @TenantId, @EmployeeId, [AdoptedPolicyId], DATEADD(DAY, @ValidDays, @Now), @ActorUserId
    FROM @Link;

    -- Sensitive: the links let anyone holding them sign, so the body is cleared once sent.
    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode])
    VALUES (@Email, @Subject, @HtmlBody, @TextBody, 1, (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId));

    INSERT INTO [tenant].[NewHireStep] ([TenantId], [EmployeeId], [StepCode], [DoneOn], [RecordedByUserId])
    SELECT @TenantId, @EmployeeId, s.[StepCode], @Today, @ActorUserId
    FROM (VALUES ('pack_sent'), ('esa_poster')) s ([StepCode])
    WHERE s.[StepCode] = 'pack_sent'
       OR EXISTS (SELECT 1 FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [JurisdictionCode] = 'ON');

    COMMIT TRANSACTION;

    SELECT COUNT(*) AS [Links] FROM @Link;
END;
