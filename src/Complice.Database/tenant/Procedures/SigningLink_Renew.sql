-- "Ask for a new link" on the page of an expired signing link (roadmap #87, slice G). Runs on a connection for the
-- token's business. Only an expired, unused link of an active employee with something left to sign can be renewed;
-- a valid or used link never can.
-- With an email address on file: a new per-person link (Channel 'renew', SentTo, the old link's author) is emailed to
-- that address only, never shown; @Subject/@Html/@Text are that email, built by the app with @NewTokenHash.
-- At most 1 an hour and 3 a day per employee.
-- Without an email address: the business's owners (or, when it has none, its users) get a short note instead, in their
-- language (@OwnerNotesJson: [{"culture":"en","subject":"...","html":"...","text":"..."}]), at most 1 a day per employee
-- (tenant.Employee.NewLinkAskedUtc).
-- Returns Outcome: 'sent' (new link emailed), 'owners' (note to the owners) or 'none' (nothing to do). The page shows
-- the same message in every case, so it never tells whether an address is on file.
-- 'sent' and 'owners' write a 'link.renewed' journal entry by the employee, detail 'email' or 'owners' (roadmap #93).
-- Errors: 50124 RENEW_LIMIT (asked too often).
CREATE PROCEDURE [tenant].[SigningLink_Renew]
    @TenantId       INT,
    @OldTokenHash   BINARY(32),
    @NewTokenHash   BINARY(32)    = NULL,
    @Subject        NVARCHAR(400) = NULL,
    @Html           NVARCHAR(MAX) = NULL,
    @Text           NVARCHAR(MAX) = NULL,
    @OwnerNotesJson NVARCHAR(MAX) = NULL,
    @ValidDays      INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @EmployeeId INT, @CreatedByUserId INT, @Email NVARCHAR(256), @AskedUtc DATETIME2(0), @JurisdictionCode CHAR(2);

    BEGIN TRANSACTION;

    -- UPDLOCK on the employee: two clicks at once count as two against the limits.
    SELECT @EmployeeId = s.[EmployeeId], @CreatedByUserId = s.[CreatedByUserId], @Email = e.[Email], @AskedUtc = e.[NewLinkAskedUtc],
           @JurisdictionCode = t.[JurisdictionCode]
    FROM [auth].[SigningToken] s
    JOIN [tenant].[Employee] e WITH (UPDLOCK, HOLDLOCK) ON e.[TenantId] = @TenantId AND e.[EmployeeId] = s.[EmployeeId] AND e.[IsArchived] = 0
    JOIN [tenant].[Tenant] t ON t.[TenantId] = @TenantId AND t.[IsArchived] = 0
    WHERE s.[TokenHash] = @OldTokenHash AND s.[TenantId] = @TenantId
      AND s.[UsedUtc] IS NULL AND s.[ExpiresUtc] <= @Now;

    IF @EmployeeId IS NULL
       OR (NOT EXISTS (SELECT 1 FROM [tenant].[fn_PendingSignatures](@TenantId) WHERE [EmployeeId] = @EmployeeId)
           AND NOT EXISTS (SELECT 1 FROM [tenant].[fn_PendingTrainings](@TenantId) WHERE [EmployeeId] = @EmployeeId))   -- roadmap #39
    BEGIN
        COMMIT TRANSACTION;
        SELECT 'none' AS [Outcome];
        RETURN;
    END;

    IF @Email IS NOT NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM [auth].[SigningToken]
                   WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [Channel] = 'renew'
                     AND [CreatedUtc] > DATEADD(HOUR, -1, @Now))
           OR (SELECT COUNT(*) FROM [auth].[SigningToken]
               WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [Channel] = 'renew'
                 AND [CreatedUtc] > DATEADD(DAY, -1, @Now)) >= 3
            THROW 50124, N'RENEW_LIMIT', 1;

        IF @NewTokenHash IS NULL OR @Subject IS NULL
        BEGIN
            COMMIT TRANSACTION;
            SELECT 'none' AS [Outcome];
            RETURN;
        END;

        INSERT INTO [auth].[SigningToken] ([TokenHash], [TenantId], [EmployeeId], [AdoptedPolicyId], [ExpiresUtc], [CreatedByUserId], [Channel], [SentTo])
        VALUES (@NewTokenHash, @TenantId, @EmployeeId, NULL, DATEADD(DAY, @ValidDays, @Now), @CreatedByUserId, 'renew', @Email);

        -- A test business (roadmap #116) emails nobody on its staff: the owner opens the links from the app.
        -- Sensitive: the link lets anyone holding it sign, so the body is cleared once sent.
        INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode], [FromName])
        SELECT @Email, @Subject, @Html, @Text, 1, @JurisdictionCode, [LegalName]
        FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [IsTest] = 0;

        EXEC [ops].[Usage_Count] @EventCode = 'link.renewed', @JurisdictionCode = @JurisdictionCode, @Detail = 'email';
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'link.renewed', @ActorEmployeeId = @EmployeeId,
            @SubjectKind = 'employee', @SubjectId = @EmployeeId, @EmployeeId = @EmployeeId, @Detail = N'email';

        COMMIT TRANSACTION;
        SELECT 'sent' AS [Outcome];
        RETURN;
    END;

    IF @AskedUtc > DATEADD(DAY, -1, @Now)
        THROW 50124, N'RENEW_LIMIT', 1;

    UPDATE [tenant].[Employee] SET [NewLinkAskedUtc] = @Now WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId;

    DECLARE @Note TABLE ([Culture] CHAR(2) PRIMARY KEY, [Subject] NVARCHAR(400), [HtmlBody] NVARCHAR(MAX), [TextBody] NVARCHAR(MAX));
    INSERT INTO @Note
    SELECT [culture], [subject], [html], [text]
    FROM OPENJSON(ISNULL(@OwnerNotesJson, N'[]')) WITH
        ([culture] CHAR(2), [subject] NVARCHAR(400), [html] NVARCHAR(MAX), [text] NVARCHAR(MAX))
    WHERE [culture] IN ('en', 'fr');

    DECLARE @HasOwner BIT = CASE WHEN EXISTS (SELECT 1 FROM [auth].[AppUser]
                                              WHERE [TenantId] = @TenantId AND [Role] = 'owner' AND [DeletedUtc] IS NULL) THEN 1 ELSE 0 END;

    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode])
    SELECT u.[Email], n.[Subject], n.[HtmlBody], n.[TextBody], 0, @JurisdictionCode
    FROM [auth].[AppUser] u
    JOIN @Note n ON n.[Culture] = CASE WHEN EXISTS (SELECT 1 FROM @Note WHERE [Culture] = u.[PreferredCulture]) THEN u.[PreferredCulture]
                                       ELSE (SELECT MIN([Culture]) FROM @Note) END
    WHERE u.[TenantId] = @TenantId AND u.[DeletedUtc] IS NULL AND (@HasOwner = 0 OR u.[Role] = 'owner');

    EXEC [ops].[Usage_Count] @EventCode = 'link.renewed', @JurisdictionCode = @JurisdictionCode, @Detail = 'owners';
    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'link.renewed', @ActorEmployeeId = @EmployeeId,
        @SubjectKind = 'employee', @SubjectId = @EmployeeId, @EmployeeId = @EmployeeId, @Detail = N'owners';

    COMMIT TRANSACTION;
    SELECT 'owners' AS [Outcome];
END;
