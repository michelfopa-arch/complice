-- Emails one news item to every confirmed subscriber of a jurisdiction, once (news.Issue keeps the record).
-- The web app renders each language once, with {{UNSUBSCRIBE_TOKEN}} where each person's unsubscribe token goes.
-- Safe with several app instances: the primary key on news.Issue lets only one queue an item.
-- Returns one row, Recipients: the number of emails queued, or NULL when the item was already sent.
CREATE PROCEDURE [news].[Issue_Queue]
    @JurisdictionCode CHAR(2),
    @Slug             VARCHAR(100),
    @SubjectEn        NVARCHAR(400),
    @HtmlEn           NVARCHAR(MAX),
    @TextEn           NVARCHAR(MAX),
    @UnsubscribeUrlEn NVARCHAR(400),
    @SubjectFr        NVARCHAR(400),
    @HtmlFr           NVARCHAR(MAX),
    @TextFr           NVARCHAR(MAX),
    @UnsubscribeUrlFr NVARCHAR(400)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Placeholder NVARCHAR(30) = N'{{UNSUBSCRIBE_TOKEN}}';

    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM [news].[Issue] WITH (UPDLOCK, HOLDLOCK) WHERE [JurisdictionCode] = @JurisdictionCode AND [Slug] = @Slug)
    BEGIN
        COMMIT TRANSACTION;
        SELECT CAST(NULL AS INT) AS [Recipients];
        RETURN;
    END;

    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [ListUnsubscribeUrl], [JurisdictionCode])
    SELECT s.[Email],
           CASE s.[Culture] WHEN 'fr' THEN @SubjectFr ELSE @SubjectEn END,
           REPLACE(CASE s.[Culture] WHEN 'fr' THEN @HtmlFr ELSE @HtmlEn END, @Placeholder, s.[UnsubscribeToken]),
           REPLACE(CASE s.[Culture] WHEN 'fr' THEN @TextFr ELSE @TextEn END, @Placeholder, s.[UnsubscribeToken]),
           REPLACE(CASE s.[Culture] WHEN 'fr' THEN @UnsubscribeUrlFr ELSE @UnsubscribeUrlEn END, @Placeholder, s.[UnsubscribeToken]),
           @JurisdictionCode
    FROM [news].[Subscriber] s
    WHERE s.[JurisdictionCode] = @JurisdictionCode AND s.[Status] = 'C' AND s.[UnsubscribeToken] IS NOT NULL;

    DECLARE @Recipients INT = @@ROWCOUNT;

    INSERT INTO [news].[Issue] ([JurisdictionCode], [Slug], [QueuedUtc], [Recipients])
    VALUES (@JurisdictionCode, @Slug, SYSUTCDATETIME(), @Recipients);

    COMMIT TRANSACTION;
    SELECT @Recipients AS [Recipients];
END;
