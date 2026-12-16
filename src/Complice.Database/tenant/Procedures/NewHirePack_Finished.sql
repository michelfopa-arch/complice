-- Roadmap #103 (NH-08): a new hire has done every step of the new-hire pack; the owners are told once by email.
-- Called by the signing page after a signature or the first open of their rights. Does something only when:
--   * the employee is active and a new hire (a first day, not added as "already working here", added at most 30 days
--     after the first day) and today is at most 30 days after the first day (the pack's window, as the rights step);
--   * their rights step is done: Ontario, the poster opened through the link ('esa_poster_open') or recorded as given
--     by the owner ('esa_poster'); Québec, the CNESST page opened through the link ('rights_open');
--   * nothing is left to sign (tenant.fn_PendingSignatures);
--   * it was not recorded before ('pack_done').
-- Then it records 'pack_done' (no user) and queues one email to each owner (or, when the business has none, each
-- user) whose email preference is on (WeeklyReminders, the same switch as the policy update emails), in their language:
-- @OwnerNotesJson [{"culture":"en","subject":"...","html":"...","text":"..."}]. Returns Done 1 when recorded, else 0.
-- Runs on a connection for the link's business.
CREATE PROCEDURE [tenant].[NewHirePack_Finished]
    @TenantId       INT,
    @EmployeeId     INT,
    @OwnerNotesJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today DATE = [rules].[fn_Today]();
    DECLARE @JurisdictionCode CHAR(2);

    BEGIN TRANSACTION;

    -- UPDLOCK on the employee: two requests at once record it once.
    SELECT @JurisdictionCode = t.[JurisdictionCode]
    FROM [tenant].[Employee] e WITH (UPDLOCK, HOLDLOCK)
    JOIN [tenant].[Tenant] t ON t.[TenantId] = e.[TenantId] AND t.[IsArchived] = 0
    WHERE e.[TenantId] = @TenantId AND e.[EmployeeId] = @EmployeeId AND e.[IsArchived] = 0
      AND e.[StartedOn] IS NOT NULL AND ISNULL(e.[AddedAsNewHire], 1) = 1
      AND e.[StartedOn] >= DATEADD(DAY, -30, CAST(e.[CreatedUtc] AS DATE))
      AND @Today <= DATEADD(DAY, 30, e.[StartedOn]);

    IF @JurisdictionCode IS NULL
       OR EXISTS (SELECT 1 FROM [tenant].[NewHireStep] WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [StepCode] = 'pack_done')
       OR NOT EXISTS (SELECT 1 FROM [tenant].[NewHireStep]
                      WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId
                        AND [StepCode] IN (CASE @JurisdictionCode WHEN 'QC' THEN 'rights_open' ELSE 'esa_poster_open' END,
                                           CASE @JurisdictionCode WHEN 'QC' THEN 'rights_open' ELSE 'esa_poster' END))
       OR EXISTS (SELECT 1 FROM [tenant].[fn_PendingSignatures](@TenantId) WHERE [EmployeeId] = @EmployeeId)
    BEGIN
        COMMIT TRANSACTION;
        SELECT CAST(0 AS BIT) AS [Done];
        RETURN;
    END;

    INSERT INTO [tenant].[NewHireStep] ([TenantId], [EmployeeId], [StepCode], [DoneOn], [RecordedByUserId])
    VALUES (@TenantId, @EmployeeId, 'pack_done', @Today, NULL);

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
    WHERE u.[TenantId] = @TenantId AND u.[DeletedUtc] IS NULL AND u.[WeeklyReminders] = 1 AND (@HasOwner = 0 OR u.[Role] = 'owner');

    COMMIT TRANSACTION;
    SELECT CAST(1 AS BIT) AS [Done];
END;
