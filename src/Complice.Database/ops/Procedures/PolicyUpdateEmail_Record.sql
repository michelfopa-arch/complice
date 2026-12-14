-- Records the policy update check of a business and queues its notice, in one transaction (roadmap #72, AD-9).
-- @VersionsJson: [{"id":12,"affected":true}], every version it was checked against (tenant.PolicyUpdateEmail_Next).
-- @EmailsJson: [{"to":"...","subject":"...","html":"...","text":"...","unsubscribe":"..."}]: one email per person,
-- covering all the affected policies; [] when none concerns the business. Only the business's own users who keep
-- reminder emails on (WeeklyReminders, the "stop these emails" link) are queued; "unsubscribe" becomes the
-- List-Unsubscribe header. Never twice for a version: returns -1 when another run already recorded one of them,
-- else the number queued. @JurisdictionCode picks the sender address (the connection has no tenant).
CREATE PROCEDURE [ops].[PolicyUpdateEmail_Record]
    @TenantId         INT,
    @JurisdictionCode CHAR(2) = NULL,
    @VersionsJson     NVARCHAR(MAX),
    @EmailsJson       NVARCHAR(MAX),
    @Now              DATETIME2(0) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Now = COALESCE(@Now, SYSUTCDATETIME());

    DECLARE @Versions TABLE ([TemplateVersionId] INT PRIMARY KEY, [IsAffected] BIT);
    INSERT INTO @Versions
    SELECT DISTINCT v.[id], v.[affected] FROM OPENJSON(@VersionsJson) WITH ([id] INT, [affected] BIT) v WHERE v.[id] IS NOT NULL;

    BEGIN TRANSACTION;

    -- Serialises runs for this business: the range lock on its rows makes a second run wait, then see the first one's rows.
    DECLARE @Locked INT = (SELECT COUNT(*) FROM [ops].[PolicyUpdateEmail] WITH (UPDLOCK, HOLDLOCK) WHERE [TenantId] = @TenantId);

    IF NOT EXISTS (SELECT 1 FROM @Versions)
       OR EXISTS (SELECT 1 FROM @Versions v JOIN [ops].[PolicyUpdateEmail] p ON p.[TenantId] = @TenantId AND p.[TemplateVersionId] = v.[TemplateVersionId])
    BEGIN
        COMMIT TRANSACTION;
        SELECT -1 AS [Queued];
        RETURN;
    END;

    DECLARE @Queued INT = 0;
    IF EXISTS (SELECT 1 FROM @Versions WHERE [IsAffected] = 1)
    BEGIN
        INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [ListUnsubscribeUrl], [JurisdictionCode])
        SELECT e.[to], e.[subject], e.[html], e.[text], e.[unsubscribe], @JurisdictionCode
        FROM OPENJSON(@EmailsJson) WITH ([to] NVARCHAR(256), [subject] NVARCHAR(400), [html] NVARCHAR(MAX), [text] NVARCHAR(MAX), [unsubscribe] NVARCHAR(400)) e
        WHERE EXISTS (SELECT 1 FROM [auth].[AppUser] u
                      WHERE u.[TenantId] = @TenantId AND u.[Email] = e.[to] AND u.[DeletedUtc] IS NULL AND u.[WeeklyReminders] = 1);
        SET @Queued = @@ROWCOUNT;
    END;

    INSERT INTO [ops].[PolicyUpdateEmail] ([TenantId], [TemplateVersionId], [CheckedUtc], [IsAffected], [EmailsQueued])
    SELECT @TenantId, [TemplateVersionId], @Now, [IsAffected], CASE WHEN [IsAffected] = 1 THEN @Queued ELSE 0 END
    FROM @Versions;

    COMMIT TRANSACTION;

    SELECT @Queued AS [Queued];
END;
