-- Stores a new sign-in code and queues its email in one transaction (AD-9, AD-11).
-- The web app generates the code and link token, hashes them and renders the email;
-- this procedure owns the rules: rate limit, expiry, and older codes stop working.
-- Errors: 50010 LOGIN_CODE_RATE_LIMIT.
CREATE PROCEDURE [auth].[LoginCode_Create]
    @Email         NVARCHAR(256),
    @CodeHash      BINARY(32),
    @LinkTokenHash BINARY(32),
    @Culture       CHAR(2),
    @Subject       NVARCHAR(400),
    @HtmlBody      NVARCHAR(MAX),
    @TextBody      NVARCHAR(MAX),
    @ValidMinutes  INT = 10,
    @MaxPerHour    INT = 5,
    @JurisdictionCode CHAR(2) = NULL   -- the site the person is on: the code comes from that province's domain
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    IF (SELECT COUNT(*) FROM [auth].[LoginCode]
        WHERE [Email] = @Email AND [CreatedUtc] > DATEADD(HOUR, -1, @Now)) >= @MaxPerHour
    BEGIN
        THROW 50010, N'LOGIN_CODE_RATE_LIMIT', 1;
    END;

    BEGIN TRANSACTION;

    -- Only the newest code works.
    UPDATE [auth].[LoginCode]
    SET [ExpiresUtc] = @Now
    WHERE [Email] = @Email AND [ConsumedUtc] IS NULL AND [ExpiresUtc] > @Now;

    INSERT INTO [auth].[LoginCode] ([Email], [CodeHash], [LinkTokenHash], [Culture], [CreatedUtc], [ExpiresUtc])
    VALUES (@Email, @CodeHash, @LinkTokenHash, @Culture, @Now, DATEADD(MINUTE, @ValidMinutes, @Now));

    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode])
    VALUES (@Email, @Subject, @HtmlBody, @TextBody, 1, @JurisdictionCode);

    COMMIT TRANSACTION;
END;
