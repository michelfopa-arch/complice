-- Records a reminder check and queues its emails, in one transaction (AD-9).
-- @EmailsJson: [{"to":"...","subject":"...","html":"...","text":"...","unsubscribe":"..."}], or [] when there is nothing to say.
-- Only users who keep the weekly reminder on are queued (all of them for a test); "unsubscribe" becomes the
-- List-Unsubscribe header (roadmap #14).
-- Only addresses of the business's own users are queued. Unless @IsTest = 1, does nothing when another run
-- already handled the business (ops.fn_ReminderIsDue), so two app instances never send it twice.
-- Returns Recorded (0 or 1) and Queued.
CREATE PROCEDURE [ops].[Reminder_Record]
    @TenantId   INT,
    @EmailsJson NVARCHAR(MAX),
    @IsTest     BIT = 0,
    @Now        DATETIME2(0) = NULL,
    @JurisdictionCode CHAR(2) = NULL  -- the business's province: picks the sender address (the connection has no tenant, so tenant.Tenant is hidden)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Now = COALESCE(@Now, SYSUTCDATETIME());

    BEGIN TRANSACTION;

    -- Serialises runs for this business: the range lock on its log rows makes a second run wait, then see the first one's row.
    DECLARE @Locked INT = (SELECT COUNT(*) FROM [ops].[ReminderLog] WITH (UPDLOCK, HOLDLOCK) WHERE [TenantId] = @TenantId);

    IF @IsTest = 0 AND NOT EXISTS (SELECT 1 FROM [ops].[fn_ReminderIsDue](@TenantId, @Now))
    BEGIN
        COMMIT TRANSACTION;
        SELECT CAST(0 AS BIT) AS [Recorded], 0 AS [Queued];
        RETURN;
    END;

    DECLARE @Email TABLE ([ToAddress] NVARCHAR(256), [Subject] NVARCHAR(400), [HtmlBody] NVARCHAR(MAX), [TextBody] NVARCHAR(MAX), [ListUnsubscribeUrl] NVARCHAR(400));
    INSERT INTO @Email
    SELECT e.[to], e.[subject], e.[html], e.[text], e.[unsubscribe]
    FROM OPENJSON(@EmailsJson) WITH ([to] NVARCHAR(256), [subject] NVARCHAR(400), [html] NVARCHAR(MAX), [text] NVARCHAR(MAX), [unsubscribe] NVARCHAR(400)) e
    WHERE EXISTS (SELECT 1 FROM [auth].[AppUser] u WHERE u.[TenantId] = @TenantId AND u.[Email] = e.[to]
                  AND u.[DeletedUtc] IS NULL AND (u.[WeeklyReminders] = 1 OR @IsTest = 1));

    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [ListUnsubscribeUrl], [JurisdictionCode])
    SELECT [ToAddress], [Subject], [HtmlBody], [TextBody], [ListUnsubscribeUrl], @JurisdictionCode FROM @Email;

    DECLARE @Queued INT = @@ROWCOUNT;

    INSERT INTO [ops].[ReminderLog] ([TenantId], [CheckedUtc], [EmailsQueued], [IsTest])
    VALUES (@TenantId, @Now, @Queued, @IsTest);

    COMMIT TRANSACTION;

    SELECT CAST(1 AS BIT) AS [Recorded], @Queued AS [Queued];
END;
