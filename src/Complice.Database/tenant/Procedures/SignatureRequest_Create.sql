-- Creates signing links for a policy in force and queues their emails (AD-9).
-- @RequestsJson: [{"employeeId":1,"tokenHash":"<64 hex>","subject":"...","html":"...","text":"..."}].
-- Skips employees who are archived, have no email or already signed. Earlier unused links for the
-- same employee and policy stop working. Returns the number of emails queued.
-- Errors: 50052 POLICY_NOT_IN_FORCE, 50060 PLAN_REQUIRED (signing links are a paid feature).
CREATE PROCEDURE [tenant].[SignatureRequest_Create]
    @TenantId        INT,
    @ActorUserId     INT,
    @AdoptedPolicyId INT,
    @RequestsJson    NVARCHAR(MAX),
    @ValidDays       INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM [tenant].[fn_PoliciesInForce](@TenantId) WHERE [AdoptedPolicyId] = @AdoptedPolicyId)
        THROW 50052, N'POLICY_NOT_IN_FORCE', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    DECLARE @Request TABLE
    (
        [EmployeeId] INT PRIMARY KEY, [Email] NVARCHAR(256), [TokenHash] BINARY(32),
        [Subject] NVARCHAR(400), [HtmlBody] NVARCHAR(MAX), [TextBody] NVARCHAR(MAX)
    );
    INSERT INTO @Request
    SELECT r.[employeeId], e.[Email], CONVERT(BINARY(32), r.[tokenHash], 2), r.[subject], r.[html], r.[text]
    FROM OPENJSON(@RequestsJson) WITH
        ([employeeId] INT, [tokenHash] CHAR(64), [subject] NVARCHAR(400), [html] NVARCHAR(MAX), [text] NVARCHAR(MAX)) r
    JOIN [tenant].[Employee] e ON e.[EmployeeId] = r.[employeeId] AND e.[TenantId] = @TenantId
    WHERE e.[IsArchived] = 0 AND e.[Email] IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM [tenant].[fn_SignaturesInForce](@TenantId) k
                      WHERE k.[EmployeeId] = e.[EmployeeId] AND k.[AdoptedPolicyId] = @AdoptedPolicyId);

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    BEGIN TRANSACTION;

    UPDATE s SET [ExpiresUtc] = DATEADD(SECOND, -1, @Now)  -- whole seconds round: stay safely in the past
    FROM [auth].[SigningToken] s
    JOIN @Request r ON r.[EmployeeId] = s.[EmployeeId]
    WHERE s.[TenantId] = @TenantId AND s.[AdoptedPolicyId] = @AdoptedPolicyId AND s.[UsedUtc] IS NULL AND s.[ExpiresUtc] > @Now;

    INSERT INTO [auth].[SigningToken] ([TokenHash], [TenantId], [EmployeeId], [AdoptedPolicyId], [ExpiresUtc], [CreatedByUserId])
    SELECT [TokenHash], @TenantId, [EmployeeId], @AdoptedPolicyId, DATEADD(DAY, @ValidDays, @Now), @ActorUserId
    FROM @Request;

    -- Sensitive: the link lets anyone holding it sign, so the body is cleared once sent.
    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode])
    SELECT [Email], [Subject], [HtmlBody], [TextBody], 1, (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId)
    FROM @Request;

    COMMIT TRANSACTION;

    SELECT COUNT(*) AS [Queued] FROM @Request;
END;
