-- Sends the automatic reminders about contracts to sign of one business (roadmap #102), as listed by
-- ops.ContractReminder_ListDue, with every rule of the policy reminders (tenant.StaffReminder_Send) checked again:
-- nothing when the business turned staff reminders off, is archived or on the free plan; a reminder is skipped when its
-- link is not the copy's latest emailed link, is used or expired, already has number - 1 reminders or more, or when
-- the contract is archived, the person archived, without an email address, or already signed.
-- @RemindersJson: [{"ofTokenId":1,"number":1,"tokenHash":"<64 hex>","subject":"...","html":"...","text":"..."}].
-- Each reminder is a new link (Channel 'reminder', ReminderOfTokenId); earlier links keep working. Returns the number queued.
CREATE PROCEDURE [tenant].[ContractReminder_Send]
    @TenantId      INT,
    @RemindersJson NVARCHAR(MAX),
    @ValidDays     INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @JurisdictionCode CHAR(2);
    SELECT @JurisdictionCode = [JurisdictionCode] FROM [tenant].[Tenant]
    WHERE [TenantId] = @TenantId AND [IsArchived] = 0 AND [StaffRemindersEnabled] = 1 AND [IsTest] = 0;   -- none from a test business (roadmap #116)

    IF @JurisdictionCode IS NULL
       OR EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, @Now) WHERE [Access] = 'free')
    BEGIN
        SELECT 0 AS [Queued];
        RETURN;
    END;

    DECLARE @Reminder TABLE
    (
        [OfTokenId] INT PRIMARY KEY, [Number] INT, [ContractSignerId] INT, [ContractId] INT, [EmployeeId] INT, [Email] NVARCHAR(256),
        [CreatedByUserId] INT, [TokenHash] BINARY(32), [Subject] NVARCHAR(400), [HtmlBody] NVARCHAR(MAX), [TextBody] NVARCHAR(MAX)
    );

    BEGIN TRANSACTION;

    INSERT INTO @Reminder
    SELECT t.[ContractTokenId], r.[number], t.[ContractSignerId], s.[ContractId], t.[EmployeeId], e.[Email], t.[CreatedByUserId],
           CONVERT(BINARY(32), r.[tokenHash], 2), r.[subject], r.[html], r.[text]
    FROM OPENJSON(@RemindersJson) WITH
        ([ofTokenId] INT, [number] INT, [tokenHash] CHAR(64), [subject] NVARCHAR(400), [html] NVARCHAR(MAX), [text] NVARCHAR(MAX)) r
    JOIN [auth].[ContractToken] t WITH (UPDLOCK, HOLDLOCK)
        ON t.[ContractTokenId] = r.[ofTokenId] AND t.[TenantId] = @TenantId AND t.[Channel] = 'email'
    JOIN [tenant].[ContractSigner] s ON s.[ContractSignerId] = t.[ContractSignerId] AND s.[TenantId] = @TenantId
    JOIN [tenant].[Contract] c ON c.[ContractId] = s.[ContractId] AND c.[TenantId] = @TenantId AND c.[ArchivedUtc] IS NULL
    JOIN [tenant].[Employee] e ON e.[TenantId] = @TenantId AND e.[EmployeeId] = t.[EmployeeId]
    WHERE r.[number] IN (1, 2)
      AND t.[UsedUtc] IS NULL AND t.[ExpiresUtc] > @Now
      AND e.[IsArchived] = 0 AND e.[Email] IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM [tenant].[ContractSignature] g WHERE g.[ContractSignerId] = s.[ContractSignerId] AND g.[Party] = 'employee')
      AND NOT EXISTS (SELECT 1 FROM [auth].[ContractToken] later
                      WHERE later.[ContractSignerId] = t.[ContractSignerId] AND later.[Channel] = 'email'
                        AND (later.[CreatedUtc] > t.[CreatedUtc]
                             OR (later.[CreatedUtc] = t.[CreatedUtc] AND later.[ContractTokenId] > t.[ContractTokenId])))
      AND (SELECT COUNT(*) FROM [auth].[ContractToken] x WHERE x.[ReminderOfTokenId] = t.[ContractTokenId]) = r.[number] - 1;

    INSERT INTO [auth].[ContractToken]
        ([TokenHash], [TenantId], [ContractSignerId], [EmployeeId], [ExpiresUtc], [CreatedByUserId], [Channel], [SentTo], [ReminderOfTokenId])
    SELECT [TokenHash], @TenantId, [ContractSignerId], [EmployeeId], DATEADD(DAY, @ValidDays, @Now), [CreatedByUserId], 'reminder', [Email], [OfTokenId]
    FROM @Reminder;

    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode], [FromName])
    SELECT [Email], [Subject], [HtmlBody], [TextBody], 1, @JurisdictionCode, (SELECT [LegalName] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId)
    FROM @Reminder;

    DECLARE @Count INT = (SELECT COUNT(*) FROM @Reminder);
    IF @Count > 0 EXEC [ops].[Usage_Count] @EventCode = 'remind.contract', @JurisdictionCode = @JurisdictionCode, @Count = @Count;

    DECLARE @EmployeeId INT, @ContractId INT, @LogDetail NVARCHAR(400);
    DECLARE reminded CURSOR LOCAL FAST_FORWARD FOR
        SELECT [EmployeeId], [ContractId], CASE [Number] WHEN 1 THEN N'3d' ELSE N'7d' END FROM @Reminder ORDER BY [OfTokenId];
    OPEN reminded;
    FETCH NEXT FROM reminded INTO @EmployeeId, @ContractId, @LogDetail;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'contract.reminded', @ActorKind = 'system',
            @SubjectKind = 'contract', @SubjectId = @ContractId, @EmployeeId = @EmployeeId, @Detail = @LogDetail;
        FETCH NEXT FROM reminded INTO @EmployeeId, @ContractId, @LogDetail;
    END;
    CLOSE reminded;
    DEALLOCATE reminded;

    COMMIT TRANSACTION;

    SELECT @Count AS [Queued];
END;
