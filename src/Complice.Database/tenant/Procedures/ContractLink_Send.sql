-- Emails each person their link to sign their copy of a contract (roadmap #102), the same way as the policy links
-- (tenant.SigningBundle_Send), and queues the emails. @RequestsJson:
-- [{"signerId":1,"tokenHash":"<64 hex>","subject":"...","html":"...","text":"..."}].
-- Skips copies of another contract or business, people archived, without an email address or who already signed.
-- Earlier unused emailed links for the same copy stop working (links shown to the owner keep working).
-- Returns the number of emails queued.
-- Errors: 50161 CONTRACT_NOT_FOUND (unknown or archived), 50060 PLAN_REQUIRED (a paid feature).
CREATE PROCEDURE [tenant].[ContractLink_Send]
    @TenantId     INT,
    @ActorUserId  INT,
    @ContractId   INT,
    @RequestsJson NVARCHAR(MAX),
    @ValidDays    INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM [tenant].[Contract] WHERE [TenantId] = @TenantId AND [ContractId] = @ContractId AND [ArchivedUtc] IS NULL)
        THROW 50161, N'CONTRACT_NOT_FOUND', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @Request TABLE
    (
        [ContractSignerId] INT PRIMARY KEY, [EmployeeId] INT, [Email] NVARCHAR(256), [TokenHash] BINARY(32),
        [Subject] NVARCHAR(400), [HtmlBody] NVARCHAR(MAX), [TextBody] NVARCHAR(MAX)
    );
    INSERT INTO @Request
    SELECT s.[ContractSignerId], e.[EmployeeId], e.[Email], CONVERT(BINARY(32), r.[tokenHash], 2), r.[subject], r.[html], r.[text]
    FROM OPENJSON(@RequestsJson) WITH
        ([signerId] INT, [tokenHash] CHAR(64), [subject] NVARCHAR(400), [html] NVARCHAR(MAX), [text] NVARCHAR(MAX)) r
    JOIN [tenant].[ContractSigner] s ON s.[ContractSignerId] = r.[signerId] AND s.[TenantId] = @TenantId AND s.[ContractId] = @ContractId
    JOIN [tenant].[Employee] e ON e.[EmployeeId] = s.[EmployeeId] AND e.[TenantId] = @TenantId
    WHERE e.[IsArchived] = 0 AND e.[Email] IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM [tenant].[ContractSignature] g WHERE g.[ContractSignerId] = s.[ContractSignerId] AND g.[Party] = 'employee');

    BEGIN TRANSACTION;

    UPDATE t SET [ExpiresUtc] = DATEADD(SECOND, -1, @Now)
    FROM [auth].[ContractToken] t
    JOIN @Request r ON r.[ContractSignerId] = t.[ContractSignerId]
    WHERE t.[TenantId] = @TenantId AND t.[Channel] IN ('email', 'reminder') AND t.[UsedUtc] IS NULL AND t.[ExpiresUtc] > @Now;

    INSERT INTO [auth].[ContractToken] ([TokenHash], [TenantId], [ContractSignerId], [EmployeeId], [ExpiresUtc], [CreatedByUserId], [Channel], [SentTo])
    SELECT [TokenHash], @TenantId, [ContractSignerId], [EmployeeId], DATEADD(DAY, @ValidDays, @Now), @ActorUserId, 'email', [Email]
    FROM @Request;

    -- A test business (roadmap #116) emails nobody on its staff: the owner opens the links from the app.
    -- Sensitive: the link lets anyone holding it sign, so the body is cleared once sent.
    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode], [FromName])
    SELECT [Email], [Subject], [HtmlBody], [TextBody], 1, (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId), (SELECT [LegalName] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId)
    FROM @Request
    WHERE (SELECT [IsTest] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId) = 0;

    DECLARE @EmployeeId INT;
    DECLARE sent CURSOR LOCAL FAST_FORWARD FOR SELECT [EmployeeId] FROM @Request ORDER BY [ContractSignerId];
    OPEN sent;
    FETCH NEXT FROM sent INTO @EmployeeId;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'contract.sent', @ActorUserId = @ActorUserId,
            @SubjectKind = 'contract', @SubjectId = @ContractId, @EmployeeId = @EmployeeId, @Detail = N'email';
        FETCH NEXT FROM sent INTO @EmployeeId;
    END;
    CLOSE sent;
    DEALLOCATE sent;

    COMMIT TRANSACTION;

    SELECT COUNT(*) AS [Queued] FROM @Request;
END;
