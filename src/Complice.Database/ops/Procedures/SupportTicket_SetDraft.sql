-- Records the reply draft made in the mailbox for a new ticket (roadmap #80): the ticket becomes "drafted". For a form
-- ticket, the draft starts the conversation, so its conversation is kept to see the reply when it is sent.
-- The AI's reading may only make the ticket more careful: @Category (a person-only category) and @AckOnly = 1 are kept,
-- and a ticket that becomes urgent here queues the operators' notice ("{number}" becomes the ticket number), once.
-- Returns 1 when saved.
CREATE PROCEDURE [ops].[SupportTicket_SetDraft]
    @SupportTicketId  INT,
    @DraftKind        CHAR(1),
    @DraftMessageId   NVARCHAR(400),
    @DraftWebLink     NVARCHAR(1000) = NULL,
    @ConversationId   NVARCHAR(400) = NULL,
    @JurisdictionCode CHAR(2) = NULL,
    @Category         VARCHAR(10) = NULL,
    @AckOnly          BIT = 0,
    @IsUrgent         BIT = 0,
    @NotifyToJson     NVARCHAR(MAX) = NULL,
    @NotifySubject    NVARCHAR(400) = NULL,
    @NotifyText       NVARCHAR(MAX) = NULL,
    @NotifyHtml       NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @WasUrgent BIT = (SELECT [IsUrgent] FROM [ops].[SupportTicket] WITH (UPDLOCK)
                              WHERE [SupportTicketId] = @SupportTicketId AND [Status] = 'new' AND [DraftMessageId] IS NULL);

    UPDATE [ops].[SupportTicket]
    SET [Status] = 'drafted', [StatusUtc] = SYSUTCDATETIME(), [DraftKind] = @DraftKind, [DraftMessageId] = @DraftMessageId,
        [DraftWebLink] = LEFT(@DraftWebLink, 1000), [DraftedUtc] = SYSUTCDATETIME(), [DraftError] = NULL,
        [ConversationId] = COALESCE([ConversationId], @ConversationId),
        [JurisdictionCode] = COALESCE(@JurisdictionCode, [JurisdictionCode]),
        [Category] = CASE WHEN @Category IN ('billing', 'privacy', 'complaint') THEN @Category ELSE [Category] END,
        [AckOnly] = CASE WHEN @AckOnly = 1 THEN 1 ELSE [AckOnly] END,
        [IsUrgent] = CASE WHEN @IsUrgent = 1 THEN 1 ELSE [IsUrgent] END
    WHERE [SupportTicketId] = @SupportTicketId AND [Status] = 'new' AND [DraftMessageId] IS NULL;

    DECLARE @Saved BIT = CAST(@@ROWCOUNT AS BIT);

    IF @Saved = 1 AND @WasUrgent = 0 AND @IsUrgent = 1 AND @NotifyToJson IS NOT NULL AND @NotifySubject IS NOT NULL
    BEGIN
        DECLARE @Number NVARCHAR(12) = CAST(@SupportTicketId AS NVARCHAR(12));
        INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody])
        SELECT DISTINCT LEFT(LTRIM(RTRIM([value])), 256), LEFT(REPLACE(@NotifySubject, N'{number}', @Number), 400),
            REPLACE(@NotifyHtml, N'{number}', @Number), REPLACE(@NotifyText, N'{number}', @Number)
        FROM OPENJSON(@NotifyToJson)
        WHERE [type] = 1 AND LTRIM(RTRIM([value])) LIKE N'%_@_%';
    END;

    COMMIT TRANSACTION;
    SELECT @Saved AS [Saved];
END;
