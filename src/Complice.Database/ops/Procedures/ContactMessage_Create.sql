-- Saves a contact-form message and, when @NotifyTo is given, queues the notice to the support address.
-- At most @MaxPerAddressPerDay from one address and @MaxPerHour for the whole site (the web app also limits each IP).
-- Returns Outcome: 'saved', 'limited' (this address) or 'busy' (site cap); nothing is saved unless 'saved'.
CREATE PROCEDURE [ops].[ContactMessage_Create]
    @JurisdictionCode    CHAR(2),
    @Culture             CHAR(2),
    @Topic               VARCHAR(20),
    @Email               NVARCHAR(256),
    @Name                NVARCHAR(100) = NULL,
    @Message             NVARCHAR(4000),
    @PagePath            NVARCHAR(200) = NULL,
    @UserId              INT = NULL,
    @TenantId            INT = NULL,
    @Reference           CHAR(8) = NULL,
    @NotifyTo            NVARCHAR(256) = NULL,
    @Subject             NVARCHAR(400) = NULL,
    @HtmlBody            NVARCHAR(MAX) = NULL,
    @TextBody            NVARCHAR(MAX) = NULL,
    @MaxPerAddressPerDay INT = 5,
    @MaxPerHour          INT = 100
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    IF (SELECT COUNT(*) FROM [ops].[ContactMessage] WHERE [CreatedUtc] > DATEADD(HOUR, -1, @Now)) >= @MaxPerHour
    BEGIN
        SELECT 'busy' AS [Outcome];
        RETURN;
    END;
    IF (SELECT COUNT(*) FROM [ops].[ContactMessage] WHERE [Email] = @Email AND [CreatedUtc] > DATEADD(DAY, -1, @Now)) >= @MaxPerAddressPerDay
    BEGIN
        SELECT 'limited' AS [Outcome];
        RETURN;
    END;

    BEGIN TRANSACTION;

    INSERT INTO [ops].[ContactMessage] ([JurisdictionCode], [Culture], [Topic], [Email], [Name], [Message], [PagePath], [UserId], [TenantId], [Reference])
    VALUES (@JurisdictionCode, @Culture, @Topic, @Email, @Name, @Message, @PagePath, @UserId, @TenantId, @Reference);

    IF @NotifyTo IS NOT NULL
        INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [JurisdictionCode])
        VALUES (@NotifyTo, @Subject, @HtmlBody, @TextBody, @JurisdictionCode);

    COMMIT TRANSACTION;
    SELECT 'saved' AS [Outcome];
END;
