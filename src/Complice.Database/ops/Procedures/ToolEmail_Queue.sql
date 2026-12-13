-- Queues a free tool's result for the address the visitor typed. Anyone can type any address, so:
-- at most @MaxPerDay results per address in 24 hours, and @MaxPerHour for the whole site.
-- Returns one row, Outcome: 'queued', 'limited' (this address) or 'busy' (whole site). Nothing is queued unless 'queued'.
CREATE PROCEDURE [ops].[ToolEmail_Queue]
    @EmailHash        BINARY(32),
    @ToolCode         VARCHAR(30),
    @JurisdictionCode CHAR(2),
    @Culture          CHAR(2),
    @ToAddress        NVARCHAR(256),
    @Subject          NVARCHAR(400),
    @HtmlBody         NVARCHAR(MAX),
    @TextBody         NVARCHAR(MAX),
    @MaxPerDay        INT = 3,
    @MaxPerHour       INT = 300
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    BEGIN TRANSACTION;

    DELETE FROM [ops].[ToolEmail] WHERE [CreatedUtc] < DATEADD(DAY, -30, @Now);

    IF (SELECT COUNT(*) FROM [ops].[ToolEmail] WITH (UPDLOCK, HOLDLOCK)
        WHERE [EmailHash] = @EmailHash AND [CreatedUtc] > DATEADD(DAY, -1, @Now)) >= @MaxPerDay
    BEGIN
        COMMIT TRANSACTION;
        SELECT 'limited' AS [Outcome];
        RETURN;
    END;

    IF (SELECT COUNT(*) FROM [ops].[ToolEmail] WHERE [CreatedUtc] > DATEADD(HOUR, -1, @Now)) >= @MaxPerHour
    BEGIN
        COMMIT TRANSACTION;
        SELECT 'busy' AS [Outcome];
        RETURN;
    END;

    INSERT INTO [ops].[ToolEmail] ([EmailHash], [ToolCode], [JurisdictionCode], [Culture], [CreatedUtc])
    VALUES (@EmailHash, @ToolCode, @JurisdictionCode, @Culture, @Now);

    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode])
    VALUES (@ToAddress, @Subject, @HtmlBody, @TextBody, 1, @JurisdictionCode);

    COMMIT TRANSACTION;
    SELECT 'queued' AS [Outcome];
END;
