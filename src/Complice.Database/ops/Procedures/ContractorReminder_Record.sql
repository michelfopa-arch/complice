-- Records the subcontractor reminder of a business and queues its emails, in one transaction (roadmap #101, AD-9).
-- @DocumentIdsJson: [12, 13], the documents the email is about (tenant.ContractorReminder_Next). @EmailsJson:
-- [{"to":"...","subject":"...","html":"...","text":"...","unsubscribe":"..."}], [] when reminders are off or the plan
-- has no reminders: the documents are recorded all the same, so nothing is sent later about them. Only the business's
-- own users who keep reminder emails on are queued. Never twice: returns -1 when one of the documents was already
-- recorded, else the number queued. @JurisdictionCode picks the sender address (the connection has no tenant).
-- @Notice: 'expiring' (the reminder 14 days before, SentUtc) or 'expired' (the final notice on the expiry day,
-- ExpiredSentUtc); each is recorded on its own, so each goes once.
CREATE PROCEDURE [ops].[ContractorReminder_Record]
    @TenantId         INT,
    @JurisdictionCode CHAR(2) = NULL,
    @DocumentIdsJson  NVARCHAR(MAX),
    @EmailsJson       NVARCHAR(MAX),
    @Now              DATETIME2(0) = NULL,
    @Notice           VARCHAR(10) = 'expiring'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Now = COALESCE(@Now, SYSUTCDATETIME());

    DECLARE @Docs TABLE ([ContractorDocumentId] INT PRIMARY KEY);
    INSERT INTO @Docs SELECT DISTINCT CAST([value] AS INT) FROM OPENJSON(@DocumentIdsJson) WHERE [value] IS NOT NULL;

    BEGIN TRANSACTION;

    IF @Notice NOT IN ('expiring', 'expired') OR NOT EXISTS (SELECT 1 FROM @Docs)
       OR EXISTS (SELECT 1 FROM @Docs d
                  LEFT JOIN [ops].[ContractorReminder] r WITH (UPDLOCK, HOLDLOCK)
                         ON r.[ContractorDocumentId] = d.[ContractorDocumentId] AND r.[TenantId] = @TenantId
                  WHERE r.[ContractorDocumentId] IS NULL
                     OR (@Notice = 'expiring' AND r.[SentUtc] IS NOT NULL)
                     OR (@Notice = 'expired' AND r.[ExpiredSentUtc] IS NOT NULL))
    BEGIN
        COMMIT TRANSACTION;
        SELECT -1 AS [Queued];
        RETURN;
    END;

    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [ListUnsubscribeUrl], [JurisdictionCode])
    SELECT e.[to], e.[subject], e.[html], e.[text], e.[unsubscribe], @JurisdictionCode
    FROM OPENJSON(@EmailsJson) WITH ([to] NVARCHAR(256), [subject] NVARCHAR(400), [html] NVARCHAR(MAX), [text] NVARCHAR(MAX), [unsubscribe] NVARCHAR(400)) e
    WHERE EXISTS (SELECT 1 FROM [auth].[AppUser] u
                  WHERE u.[TenantId] = @TenantId AND u.[Email] = e.[to] AND u.[DeletedUtc] IS NULL AND u.[WeeklyReminders] = 1);
    DECLARE @Queued INT = @@ROWCOUNT;

    UPDATE r SET [SentUtc] = CASE WHEN @Notice = 'expiring' THEN @Now ELSE r.[SentUtc] END,
                 [EmailsQueued] = CASE WHEN @Notice = 'expiring' THEN @Queued ELSE r.[EmailsQueued] END,
                 [ExpiredSentUtc] = CASE WHEN @Notice = 'expired' THEN @Now ELSE r.[ExpiredSentUtc] END,
                 [ExpiredEmailsQueued] = CASE WHEN @Notice = 'expired' THEN @Queued ELSE r.[ExpiredEmailsQueued] END
    FROM [ops].[ContractorReminder] r JOIN @Docs d ON d.[ContractorDocumentId] = r.[ContractorDocumentId];

    COMMIT TRANSACTION;

    SELECT @Queued AS [Queued];
END;
