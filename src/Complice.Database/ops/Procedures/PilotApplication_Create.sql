-- Saves a pilot programme application (roadmap #58) and, when @NotifyTo is given, queues the notice to the support
-- address. At most @MaxPerAddressPerDay from one address and @MaxPerHour for the whole site (the web app also limits
-- each IP). Returns Outcome: 'saved', 'limited' (this address) or 'busy' (site cap); nothing is saved unless 'saved'.
-- The same application sent again within a day (the Back button, then Send) answers 'saved' without a second row or
-- a second notice (pilot ads QA 2026-12-25, m2).
CREATE PROCEDURE [ops].[PilotApplication_Create]
    @JurisdictionCode    CHAR(2),
    @Culture             CHAR(2),
    @BusinessName        NVARCHAR(200),
    @ContactName         NVARCHAR(100),
    @Email               NVARCHAR(256),
    @EmployeeBand        VARCHAR(10),
    @Sector              VARCHAR(20),
    @Hope                NVARCHAR(2000),
    @ConsentText         NVARCHAR(500),
    @Source              VARCHAR(40) = NULL,
    @NotifyTo            NVARCHAR(256) = NULL,
    @Subject             NVARCHAR(400) = NULL,
    @HtmlBody            NVARCHAR(MAX) = NULL,
    @TextBody            NVARCHAR(MAX) = NULL,
    @MaxPerAddressPerDay INT = 3,
    @MaxPerHour          INT = 50
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    IF (SELECT COUNT(*) FROM [ops].[PilotApplication] WHERE [CreatedUtc] > DATEADD(HOUR, -1, @Now)) >= @MaxPerHour
    BEGIN
        SELECT 'busy' AS [Outcome];
        RETURN;
    END;
    IF EXISTS (SELECT 1 FROM [ops].[PilotApplication] WHERE [Email] = @Email AND [BusinessName] = @BusinessName AND [Hope] = @Hope
               AND [CreatedUtc] > DATEADD(DAY, -1, @Now))
    BEGIN
        SELECT 'saved' AS [Outcome];
        RETURN;
    END;
    IF (SELECT COUNT(*) FROM [ops].[PilotApplication] WHERE [Email] = @Email AND [CreatedUtc] > DATEADD(DAY, -1, @Now)) >= @MaxPerAddressPerDay
    BEGIN
        SELECT 'limited' AS [Outcome];
        RETURN;
    END;

    BEGIN TRANSACTION;

    INSERT INTO [ops].[PilotApplication] ([JurisdictionCode], [Culture], [BusinessName], [ContactName], [Email], [EmployeeBand], [Sector], [Hope], [ConsentText], [Source])
    VALUES (@JurisdictionCode, @Culture, @BusinessName, @ContactName, @Email, @EmployeeBand, @Sector, @Hope, @ConsentText, @Source);

    IF @NotifyTo IS NOT NULL
        INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [JurisdictionCode])
        VALUES (@NotifyTo, @Subject, @HtmlBody, @TextBody, @JurisdictionCode);

    COMMIT TRANSACTION;
    SELECT 'saved' AS [Outcome];
END;
