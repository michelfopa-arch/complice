-- Someone asked for the newsletter: records the request and queues the confirmation email (double opt-in, CASL).
-- The web app generates the confirmation token, hashes it and renders the email; this procedure owns the rules.
-- Returns one row, Outcome:
--   'queued'    the confirmation email is queued
--   'confirmed' already subscribed: no email
--   'throttled' a confirmation went out less than 10 minutes ago, or 5 were sent already: no email
-- The page shows the same message for all three, so it never tells whether an address is subscribed.
CREATE PROCEDURE [news].[Subscriber_Request]
    @Email            NVARCHAR(256),
    @JurisdictionCode CHAR(2),
    @Culture          CHAR(2),
    @ConsentText      NVARCHAR(1000),
    @ConfirmTokenHash BINARY(32),
    @Subject          NVARCHAR(400),
    @HtmlBody         NVARCHAR(MAX),
    @TextBody         NVARCHAR(MAX),
    @ValidDays        INT = 7,
    @MaxConfirmations INT = 5
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    BEGIN TRANSACTION;

    -- Requests never confirmed are not consent: forget them after 30 days.
    DELETE FROM [news].[Subscriber]
    WHERE [Status] = 'P' AND [RequestedUtc] < DATEADD(DAY, -30, @Now);

    DECLARE @Status CHAR(1), @Sent TINYINT, @Last DATETIME2(0);
    SELECT @Status = [Status], @Sent = [ConfirmationsSent], @Last = [LastConfirmationUtc]
    FROM [news].[Subscriber] WITH (UPDLOCK, HOLDLOCK)
    WHERE [Email] = @Email AND [JurisdictionCode] = @JurisdictionCode;

    IF @Status = 'C'
    BEGIN
        COMMIT TRANSACTION;
        SELECT 'confirmed' AS [Outcome];
        RETURN;
    END;

    IF @Status = 'P' AND (@Last > DATEADD(MINUTE, -10, @Now) OR @Sent >= @MaxConfirmations)
    BEGIN
        COMMIT TRANSACTION;
        SELECT 'throttled' AS [Outcome];
        RETURN;
    END;

    IF @Status IS NULL
    BEGIN
        INSERT INTO [news].[Subscriber] ([Email], [JurisdictionCode], [Culture], [ConsentText], [ConfirmTokenHash],
            [ConfirmExpiresUtc], [ConfirmationsSent], [LastConfirmationUtc], [RequestedUtc])
        VALUES (@Email, @JurisdictionCode, @Culture, @ConsentText, @ConfirmTokenHash,
            DATEADD(DAY, @ValidDays, @Now), 1, @Now, @Now);
    END
    ELSE
    BEGIN
        -- Pending again, or unsubscribed and asking again: a new request with its own consent and confirmation.
        UPDATE [news].[Subscriber]
        SET [Status] = 'P',
            [Culture] = @Culture,
            [ConsentText] = @ConsentText,
            [ConfirmTokenHash] = @ConfirmTokenHash,
            [ConfirmExpiresUtc] = DATEADD(DAY, @ValidDays, @Now),
            [ConfirmationsSent] = CASE WHEN [Status] = 'U' THEN 1 ELSE [ConfirmationsSent] + 1 END,
            [LastConfirmationUtc] = @Now,
            [RequestedUtc] = @Now
        WHERE [Email] = @Email AND [JurisdictionCode] = @JurisdictionCode;
    END;

    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [JurisdictionCode])
    VALUES (@Email, @Subject, @HtmlBody, @TextBody, @JurisdictionCode);

    COMMIT TRANSACTION;
    SELECT 'queued' AS [Outcome];
END;
