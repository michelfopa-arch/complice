-- Records a trial email and queues it for the business's owners, in one transaction (roadmap #50, AD-9).
-- @EmailsJson: [{"to":"...","subject":"...","html":"...","text":"...","unsubscribe":"..."}]; only addresses of the
-- business's owners who keep reminder emails on are queued, "unsubscribe" as the List-Unsubscribe header. Each
-- email goes once: returns -1 when another run already recorded it, else the number queued.
-- @JurisdictionCode picks the sender address (the connection has no tenant, so tenant.Tenant is hidden).
CREATE PROCEDURE [ops].[TrialEmail_Record]
    @TenantId         INT,
    @EmailCode        VARCHAR(10),
    @JurisdictionCode CHAR(2),
    @EmailsJson       NVARCHAR(MAX),
    @Now              DATETIME2(0) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Now = COALESCE(@Now, SYSUTCDATETIME());

    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM [ops].[TrialEmail] WITH (UPDLOCK, HOLDLOCK) WHERE [TenantId] = @TenantId AND [EmailCode] = @EmailCode)
    BEGIN
        COMMIT TRANSACTION;
        SELECT -1 AS [Queued];
        RETURN;
    END;

    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [ListUnsubscribeUrl], [JurisdictionCode])
    SELECT e.[to], e.[subject], e.[html], e.[text], e.[unsubscribe], @JurisdictionCode
    FROM OPENJSON(@EmailsJson) WITH ([to] NVARCHAR(256), [subject] NVARCHAR(400), [html] NVARCHAR(MAX), [text] NVARCHAR(MAX), [unsubscribe] NVARCHAR(400)) e
    WHERE EXISTS (SELECT 1 FROM [auth].[AppUser] u
                  WHERE u.[TenantId] = @TenantId AND u.[Email] = e.[to] AND u.[Role] = 'owner' AND u.[WeeklyReminders] = 1 AND u.[DeletedUtc] IS NULL);
    DECLARE @Queued INT = @@ROWCOUNT;

    INSERT INTO [ops].[TrialEmail] ([TenantId], [EmailCode], [SentUtc], [EmailsQueued])
    VALUES (@TenantId, @EmailCode, @Now, @Queued);

    COMMIT TRANSACTION;

    SELECT @Queued AS [Queued];
END;
