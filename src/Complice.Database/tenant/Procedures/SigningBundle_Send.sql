-- Emails each person one link for every policy they have to sign (roadmap #87, AD-9), and queues the emails.
-- Replaces the one-policy requests: the link covers what is pending when it is opened (tenant.fn_PendingSignatures).
-- @RequestsJson: [{"employeeId":1,"tokenHash":"<64 hex>","subject":"...","html":"...","text":"...","isPack":false}].
-- isPack (simplify review 2026-12-16, change 3): the email is a new hire's pack (their rights, then the policies), the
-- only way a pack is sent: records 'pack_sent' for today, and in Ontario 'esa_poster_link' too (the email links to the
-- poster; the owner confirms later that it was given, NH-04).
-- Skips people who are archived, have no email, belong to another business, or have nothing pending; with
-- @AdoptedPolicyId (the policy page's button), people who have nothing pending for that policy.
-- Earlier unused emailed links of the same people stop working (links shown to the owner keep working).
-- The link records how it was sent (Channel 'email') and the address (SentTo). Returns the number of emails queued.
-- @SkipEmailedAfterUtc (roadmap #87, "Send all"): the time the owner's page was shown; people Complice emailed a link
-- after it are skipped, so a double click or a second tab sends nothing twice (the sends of a business run one after the other).
-- Errors: 50052 POLICY_NOT_IN_FORCE (@AdoptedPolicyId given and not in force), 50060 PLAN_REQUIRED (a paid feature).
CREATE PROCEDURE [tenant].[SigningBundle_Send]
    @TenantId        INT,
    @ActorUserId     INT,
    @AdoptedPolicyId INT = NULL,
    @RequestsJson    NVARCHAR(MAX),
    @ValidDays       INT = 30,
    @SkipEmailedAfterUtc DATETIME2(0) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @AdoptedPolicyId IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM [tenant].[fn_PoliciesInForce](@TenantId) WHERE [AdoptedPolicyId] = @AdoptedPolicyId)
        THROW 50052, N'POLICY_NOT_IN_FORCE', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    -- LR3-05 (quality loop round 3): the sends of one business run one after the other, so a double click's second
    -- request sees the first one's link and skips the person (@SkipEmailedAfterUtc). Before, both passed the check at once,
    -- the person got two emails and the first link was ended by the second.
    BEGIN TRANSACTION;
    DECLARE @LockName NVARCHAR(255) = CONCAT(N'tenant.SigningBundle_Send:', @TenantId);
    EXEC sp_getapplock @Resource = @LockName, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    DECLARE @Pending TABLE ([EmployeeId] INT, [AdoptedPolicyId] INT, PRIMARY KEY ([EmployeeId], [AdoptedPolicyId]));
    INSERT INTO @Pending SELECT [EmployeeId], [AdoptedPolicyId] FROM [tenant].[fn_PendingSignatures](@TenantId);

    DECLARE @Request TABLE
    (
        [EmployeeId] INT PRIMARY KEY, [Email] NVARCHAR(256), [TokenHash] BINARY(32),
        [Subject] NVARCHAR(400), [HtmlBody] NVARCHAR(MAX), [TextBody] NVARCHAR(MAX), [IsPack] BIT
    );
    INSERT INTO @Request
    SELECT r.[employeeId], e.[Email], CONVERT(BINARY(32), r.[tokenHash], 2), r.[subject], r.[html], r.[text], ISNULL(r.[isPack], 0)
    FROM OPENJSON(@RequestsJson) WITH
        ([employeeId] INT, [tokenHash] CHAR(64), [subject] NVARCHAR(400), [html] NVARCHAR(MAX), [text] NVARCHAR(MAX), [isPack] BIT) r
    JOIN [tenant].[Employee] e ON e.[EmployeeId] = r.[employeeId] AND e.[TenantId] = @TenantId
    WHERE e.[IsArchived] = 0 AND e.[Email] IS NOT NULL
      AND (EXISTS (SELECT 1 FROM @Pending p
                   WHERE p.[EmployeeId] = e.[EmployeeId] AND (@AdoptedPolicyId IS NULL OR p.[AdoptedPolicyId] = @AdoptedPolicyId))
           -- Roadmap #39: the same link covers the trainings the person has to take.
           OR (@AdoptedPolicyId IS NULL AND EXISTS (SELECT 1 FROM [tenant].[fn_PendingTrainings](@TenantId) t WHERE t.[EmployeeId] = e.[EmployeeId])))
      AND (@SkipEmailedAfterUtc IS NULL OR NOT EXISTS
           (SELECT 1 FROM [auth].[SigningToken] s
            WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = e.[EmployeeId] AND s.[Channel] = 'email'
              AND s.[CreatedUtc] > @SkipEmailedAfterUtc));

    -- The new link covers everything, so earlier emailed links (one-policy or per-person) end.
    UPDATE s SET [ExpiresUtc] = DATEADD(SECOND, -1, @Now)  -- whole seconds round: stay safely in the past
    FROM [auth].[SigningToken] s
    JOIN @Request r ON r.[EmployeeId] = s.[EmployeeId]
    WHERE s.[TenantId] = @TenantId AND s.[IsShownLink] = 0 AND s.[UsedUtc] IS NULL AND s.[ExpiresUtc] > @Now;

    INSERT INTO [auth].[SigningToken] ([TokenHash], [TenantId], [EmployeeId], [AdoptedPolicyId], [ExpiresUtc], [CreatedByUserId], [Channel], [SentTo])
    SELECT [TokenHash], @TenantId, [EmployeeId], NULL, DATEADD(DAY, @ValidDays, @Now), @ActorUserId, 'email', [Email]
    FROM @Request;

    -- A test business (roadmap #116) emails nobody on its staff: the owner opens the links from the app.
    -- Sensitive: the link lets anyone holding it sign, so the body is cleared once sent.
    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode], [FromName])
    SELECT [Email], [Subject], [HtmlBody], [TextBody], 1, (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId), (SELECT [LegalName] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId)
    FROM @Request
    WHERE (SELECT [IsTest] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId) = 0;

    INSERT INTO [tenant].[NewHireStep] ([TenantId], [EmployeeId], [StepCode], [DoneOn], [RecordedByUserId])
    SELECT @TenantId, r.[EmployeeId], s.[StepCode], [rules].[fn_Today](), @ActorUserId
    FROM @Request r
    CROSS JOIN (VALUES ('pack_sent'), ('esa_poster_link')) s ([StepCode])
    WHERE r.[IsPack] = 1
      AND (s.[StepCode] = 'pack_sent' OR EXISTS (SELECT 1 FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [JurisdictionCode] = 'ON'));

    -- Roadmap #93: one journal entry per person, with the number of policies the link covers.
    DECLARE @EmployeeId INT, @LogDetail NVARCHAR(400);
    DECLARE sent CURSOR LOCAL FAST_FORWARD FOR
        SELECT r.[EmployeeId], CONCAT(N'email ', (SELECT COUNT(*) FROM @Pending p WHERE p.[EmployeeId] = r.[EmployeeId]))
        FROM @Request r ORDER BY r.[EmployeeId];
    OPEN sent;
    FETCH NEXT FROM sent INTO @EmployeeId, @LogDetail;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'link.sent', @ActorUserId = @ActorUserId,
            @SubjectKind = 'employee', @SubjectId = @EmployeeId, @EmployeeId = @EmployeeId, @Detail = @LogDetail;
        FETCH NEXT FROM sent INTO @EmployeeId, @LogDetail;
    END;
    CLOSE sent;
    DEALLOCATE sent;

    COMMIT TRANSACTION;

    SELECT COUNT(*) AS [Queued] FROM @Request;
END;
