-- Makes the ticket of one support message (roadmap #80). Idempotent: the same Graph message, contact message or pilot
-- application twice gives the same ticket (Created = 0) and queues nothing. For an urgent ticket made now, queues the
-- notice to the operators (@NotifyToJson, a JSON array of addresses) in the same transaction; "{number}" in the
-- subject and bodies becomes the ticket number.
-- Returns one row: SupportTicketId, Created.
CREATE PROCEDURE [ops].[SupportTicket_Create]
    @Source             VARCHAR(10),
    @ReceivedUtc        DATETIME2(0),
    @FromAddress        NVARCHAR(256),
    @FromName           NVARCHAR(200) = NULL,
    @ToAddress          NVARCHAR(256) = NULL,
    @Subject            NVARCHAR(400) = NULL,
    @UserId             INT = NULL,
    @TenantId           INT = NULL,
    @JurisdictionCode   CHAR(2) = NULL,
    @Culture            CHAR(2),
    @Category           VARCHAR(10),
    @IsUrgent           BIT,
    @AckOnly            BIT,
    @GraphMessageId     NVARCHAR(400) = NULL,
    @ConversationId     NVARCHAR(400) = NULL,
    @WebLink            NVARCHAR(1000) = NULL,
    @ContactMessageId   INT = NULL,
    @PilotApplicationId INT = NULL,
    @Excerpt            NVARCHAR(300),
    @Body               NVARCHAR(MAX) = NULL,
    @NotifyToJson       NVARCHAR(MAX) = NULL,
    @NotifySubject      NVARCHAR(400) = NULL,
    @NotifyText         NVARCHAR(MAX) = NULL,
    @NotifyHtml         NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @Id INT = (
        SELECT TOP (1) [SupportTicketId] FROM [ops].[SupportTicket] WITH (UPDLOCK, HOLDLOCK)
        WHERE ([GraphMessageId] = @GraphMessageId AND @GraphMessageId IS NOT NULL)
           OR ([ContactMessageId] = @ContactMessageId AND @ContactMessageId IS NOT NULL)
           OR ([PilotApplicationId] = @PilotApplicationId AND @PilotApplicationId IS NOT NULL));

    IF @Id IS NOT NULL
    BEGIN
        COMMIT TRANSACTION;
        SELECT @Id AS [SupportTicketId], CAST(0 AS BIT) AS [Created];
        RETURN;
    END;

    INSERT INTO [ops].[SupportTicket] ([Source], [ReceivedUtc], [FromAddress], [FromName], [ToAddress], [Subject], [UserId], [TenantId],
        [JurisdictionCode], [Culture], [Category], [IsUrgent], [AckOnly], [GraphMessageId], [ConversationId], [WebLink],
        [ContactMessageId], [PilotApplicationId], [Excerpt], [Body])
    VALUES (@Source, @ReceivedUtc, LEFT(@FromAddress, 256), LEFT(@FromName, 200), LEFT(@ToAddress, 256), LEFT(@Subject, 400), @UserId, @TenantId,
        @JurisdictionCode, @Culture, @Category, @IsUrgent, @AckOnly, @GraphMessageId, @ConversationId, LEFT(@WebLink, 1000),
        @ContactMessageId, @PilotApplicationId, LEFT(@Excerpt, 300), @Body);
    SET @Id = SCOPE_IDENTITY();

    IF @IsUrgent = 1 AND @NotifyToJson IS NOT NULL AND @NotifySubject IS NOT NULL
    BEGIN
        DECLARE @Number NVARCHAR(12) = CAST(@Id AS NVARCHAR(12));
        INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody])
        SELECT DISTINCT LEFT(LTRIM(RTRIM([value])), 256), LEFT(REPLACE(@NotifySubject, N'{number}', @Number), 400),
            REPLACE(@NotifyHtml, N'{number}', @Number), REPLACE(@NotifyText, N'{number}', @Number)
        FROM OPENJSON(@NotifyToJson)
        WHERE [type] = 1 AND LTRIM(RTRIM([value])) LIKE N'%_@_%';
    END;

    COMMIT TRANSACTION;
    SELECT @Id AS [SupportTicketId], CAST(1 AS BIT) AS [Created];
END;
