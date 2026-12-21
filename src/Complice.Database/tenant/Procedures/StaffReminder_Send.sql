-- Sends the automatic reminders to staff of one business (roadmap #87, slice G), as listed by
-- ops.StaffReminder_ListDue. Run on a connection for the business: everything is checked again here.
-- @RemindersJson: [{"ofTokenId":1,"number":1,"tokenHash":"<64 hex>","subject":"...","html":"...","text":"..."}].
-- Nothing is sent when the business turned staff reminders off, is archived, or is on the free plan. A reminder is
-- skipped when its link (ofTokenId) is not this business's latest emailed link for that person, is used or expired,
-- already has number - 1 reminders or more (never a third, never twice the same), or when the person is archived,
-- has no email address or has nothing left to sign.
-- Each reminder is a new per-person link (Channel 'reminder', ReminderOfTokenId, SentTo, the emailed link's author),
-- valid @ValidDays; earlier links keep working. The email is sensitive (it holds a link that signs).
-- Returns the number of reminders queued.
CREATE PROCEDURE [tenant].[StaffReminder_Send]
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

    DECLARE @Pending TABLE ([EmployeeId] INT PRIMARY KEY);
    INSERT INTO @Pending SELECT [EmployeeId] FROM [tenant].[fn_PendingSignatures](@TenantId)
                         UNION SELECT [EmployeeId] FROM [tenant].[fn_PendingTrainings](@TenantId);   -- roadmap #39: trainings too

    DECLARE @Reminder TABLE
    (
        [OfTokenId] INT PRIMARY KEY, [Number] INT, [EmployeeId] INT, [Email] NVARCHAR(256), [CreatedByUserId] INT,
        [TokenHash] BINARY(32), [Subject] NVARCHAR(400), [HtmlBody] NVARCHAR(MAX), [TextBody] NVARCHAR(MAX)
    );

    BEGIN TRANSACTION;

    -- UPDLOCK on the emailed links: two app instances cannot both send the same reminder.
    INSERT INTO @Reminder
    SELECT s.[SigningTokenId], r.[number], s.[EmployeeId], e.[Email], s.[CreatedByUserId],
           CONVERT(BINARY(32), r.[tokenHash], 2), r.[subject], r.[html], r.[text]
    FROM OPENJSON(@RemindersJson) WITH
        ([ofTokenId] INT, [number] INT, [tokenHash] CHAR(64), [subject] NVARCHAR(400), [html] NVARCHAR(MAX), [text] NVARCHAR(MAX)) r
    JOIN [auth].[SigningToken] s WITH (UPDLOCK, HOLDLOCK)
        ON s.[SigningTokenId] = r.[ofTokenId] AND s.[TenantId] = @TenantId AND s.[Channel] = 'email'
    JOIN [tenant].[Employee] e ON e.[TenantId] = @TenantId AND e.[EmployeeId] = s.[EmployeeId]
    WHERE r.[number] IN (1, 2)
      AND s.[UsedUtc] IS NULL AND s.[ExpiresUtc] > @Now
      AND e.[IsArchived] = 0 AND e.[Email] IS NOT NULL
      AND e.[EmployeeId] IN (SELECT [EmployeeId] FROM @Pending)
      AND NOT EXISTS (SELECT 1 FROM [auth].[SigningToken] later
                      WHERE later.[TenantId] = @TenantId AND later.[EmployeeId] = s.[EmployeeId] AND later.[Channel] = 'email'
                        AND (later.[CreatedUtc] > s.[CreatedUtc]
                             OR (later.[CreatedUtc] = s.[CreatedUtc] AND later.[SigningTokenId] > s.[SigningTokenId])))
      AND (SELECT COUNT(*) FROM [auth].[SigningToken] x WHERE x.[ReminderOfTokenId] = s.[SigningTokenId]) = r.[number] - 1;

    INSERT INTO [auth].[SigningToken]
        ([TokenHash], [TenantId], [EmployeeId], [AdoptedPolicyId], [ExpiresUtc], [CreatedByUserId], [Channel], [SentTo], [ReminderOfTokenId])
    SELECT [TokenHash], @TenantId, [EmployeeId], NULL, DATEADD(DAY, @ValidDays, @Now), [CreatedByUserId], 'reminder', [Email], [OfTokenId]
    FROM @Reminder;

    -- Sensitive: the link lets anyone holding it sign, so the body is cleared once sent.
    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode], [FromName])
    SELECT [Email], [Subject], [HtmlBody], [TextBody], 1, @JurisdictionCode, (SELECT [LegalName] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId)
    FROM @Reminder;

    DECLARE @First INT = (SELECT COUNT(*) FROM @Reminder WHERE [Number] = 1);
    DECLARE @Second INT = (SELECT COUNT(*) FROM @Reminder WHERE [Number] = 2);
    IF @First > 0 EXEC [ops].[Usage_Count] @EventCode = 'remind.staff', @JurisdictionCode = @JurisdictionCode, @Detail = '3d', @Count = @First;
    IF @Second > 0 EXEC [ops].[Usage_Count] @EventCode = 'remind.staff', @JurisdictionCode = @JurisdictionCode, @Detail = '7d', @Count = @Second;

    -- Roadmap #93: one journal entry per reminder, by Complice (system).
    DECLARE @EmployeeId INT, @LogDetail NVARCHAR(400);
    DECLARE reminded CURSOR LOCAL FAST_FORWARD FOR
        SELECT [EmployeeId], CASE [Number] WHEN 1 THEN N'3d' ELSE N'7d' END FROM @Reminder ORDER BY [OfTokenId];
    OPEN reminded;
    FETCH NEXT FROM reminded INTO @EmployeeId, @LogDetail;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'link.reminded', @ActorKind = 'system',
            @SubjectKind = 'employee', @SubjectId = @EmployeeId, @EmployeeId = @EmployeeId, @Detail = @LogDetail;
        FETCH NEXT FROM reminded INTO @EmployeeId, @LogDetail;
    END;
    CLOSE reminded;
    DEALLOCATE reminded;

    COMMIT TRANSACTION;

    SELECT @First + @Second AS [Queued];
END;
