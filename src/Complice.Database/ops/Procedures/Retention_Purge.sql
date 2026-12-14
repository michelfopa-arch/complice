-- Deletes personal data the app no longer needs, as the privacy policy promises (roadmap #12). Run daily by the
-- web app's RetentionWorker; safe to run again or from two app instances.
--   Sign-in codes:              30 days after they expired
--   Emails sent or given up:    90 days after they were queued (sign-in codes and tool results lose their body when sent)
--   Newsletter requests never confirmed: 30 days
--   Tool email counts (hashes): 30 days
--   Contact-form messages:      1 year
--   Pilot applications:         1 year
--   Support emails (roadmap #80): the email's body after 90 days, the ticket after 1 year
--   Error log (ops.AppError):   30 days after the error was last seen
-- Business records (signatures, evidence, training, files) are not touched: they stay while the account exists.
-- Returns one row with the number of rows deleted from each table.
CREATE PROCEDURE [ops].[Retention_Purge]
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @LoginCodes INT, @Emails INT, @Requests INT, @ToolEmails INT, @ContactMessages INT, @AppErrors INT, @PilotApplications INT,
        @SupportBodies INT, @SupportTickets INT;

    DELETE FROM [auth].[LoginCode] WHERE [ExpiresUtc] < DATEADD(DAY, -30, @Now);
    SET @LoginCodes = @@ROWCOUNT;

    DELETE FROM [ops].[EmailOutbox] WHERE [Status] IN ('S', 'F') AND [CreatedUtc] < DATEADD(DAY, -90, @Now);
    SET @Emails = @@ROWCOUNT;

    DELETE FROM [news].[Subscriber] WHERE [Status] = 'P' AND [RequestedUtc] < DATEADD(DAY, -30, @Now);
    SET @Requests = @@ROWCOUNT;

    DELETE FROM [ops].[ToolEmail] WHERE [CreatedUtc] < DATEADD(DAY, -30, @Now);
    SET @ToolEmails = @@ROWCOUNT;

    DELETE FROM [ops].[ContactMessage] WHERE [CreatedUtc] < DATEADD(YEAR, -1, @Now);
    SET @ContactMessages = @@ROWCOUNT;

    DELETE FROM [ops].[PilotApplication] WHERE [CreatedUtc] < DATEADD(YEAR, -1, @Now);
    SET @PilotApplications = @@ROWCOUNT;

    UPDATE [ops].[SupportTicket] SET [Body] = NULL WHERE [Body] IS NOT NULL AND [ReceivedUtc] < DATEADD(DAY, -90, @Now);
    SET @SupportBodies = @@ROWCOUNT;

    DELETE FROM [ops].[SupportTicket] WHERE [ReceivedUtc] < DATEADD(YEAR, -1, @Now);
    SET @SupportTickets = @@ROWCOUNT;

    DELETE FROM [ops].[AppError] WHERE [LastSeenUtc] < DATEADD(DAY, -30, @Now);
    SET @AppErrors = @@ROWCOUNT;

    SELECT @LoginCodes AS [LoginCodes], @Emails AS [Emails], @Requests AS [NewsletterRequests], @ToolEmails AS [ToolEmails], @ContactMessages AS [ContactMessages], @AppErrors AS [AppErrors], @PilotApplications AS [PilotApplications],
        @SupportBodies AS [SupportBodies], @SupportTickets AS [SupportTickets];
END;
