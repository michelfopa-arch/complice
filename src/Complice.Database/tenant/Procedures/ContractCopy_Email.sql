-- Emails the signed copy of one person's contract to the two parties, once every party signed (roadmap #102): the
-- person (their address on file) and the user who countersigned for the employer. Nobody else: never Complice's own
-- mailboxes. @EmailsJson: [{"party":"employee","subject":"...","html":"...","text":"...","attach":true}] (one per
-- party, in that party's language). attach: the signed copy goes as a file (SignedFileKey); false when it is too large
-- for the email provider (the email then says so). @TokenHash: the person's download link (Channel
-- 'copy'), in both cases; the employer's email links to the contract page. Returns the number of emails queued.
CREATE PROCEDURE [tenant].[ContractCopy_Email]
    @TenantId         INT,
    @ContractSignerId INT,
    @EmailsJson       NVARCHAR(MAX),
    @FileName         NVARCHAR(200),
    @TokenHash        BINARY(32) = NULL,
    @ValidDays        INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SignedFileKey NVARCHAR(400), @EmployeeId INT;
    SELECT @SignedFileKey = [SignedFileKey], @EmployeeId = [EmployeeId]
    FROM [tenant].[ContractSigner] WHERE [TenantId] = @TenantId AND [ContractSignerId] = @ContractSignerId AND [CompletedUtc] IS NOT NULL;
    IF @SignedFileKey IS NULL
    BEGIN
        SELECT 0 AS [Queued];
        RETURN;
    END;

    DECLARE @Email TABLE ([Party] VARCHAR(8), [ToAddress] NVARCHAR(256), [Subject] NVARCHAR(400), [HtmlBody] NVARCHAR(MAX), [TextBody] NVARCHAR(MAX), [Attach] BIT);
    INSERT INTO @Email
    SELECT j.[party],
           CASE j.[party]
               WHEN 'employee' THEN (SELECT e.[Email] FROM [tenant].[Employee] e WHERE e.[TenantId] = @TenantId AND e.[EmployeeId] = @EmployeeId)
               WHEN 'employer' THEN (SELECT u.[Email] FROM [tenant].[ContractSignature] g JOIN [auth].[AppUser] u ON u.[UserId] = g.[UserId]
                                     WHERE g.[ContractSignerId] = @ContractSignerId AND g.[Party] = 'employer') END,
           j.[subject], j.[html], j.[text], j.[attach]
    FROM OPENJSON(@EmailsJson) WITH ([party] VARCHAR(8), [subject] NVARCHAR(400), [html] NVARCHAR(MAX), [text] NVARCHAR(MAX), [attach] BIT) j
    WHERE j.[party] IN ('employee', 'employer');
    DELETE FROM @Email WHERE [ToAddress] IS NULL;
    -- A test business (roadmap #116) emails nobody on its staff; the owner's own copy goes.
    DELETE FROM @Email WHERE [Party] = 'employee' AND (SELECT [IsTest] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId) = 1;
    -- One email per party at most.
    WITH [ranked] AS (SELECT ROW_NUMBER() OVER (PARTITION BY [Party] ORDER BY (SELECT 0)) AS [n] FROM @Email) DELETE FROM [ranked] WHERE [n] > 1;

    BEGIN TRANSACTION;

    IF @TokenHash IS NOT NULL AND EXISTS (SELECT 1 FROM @Email WHERE [Party] = 'employee')
        INSERT INTO [auth].[ContractToken] ([TokenHash], [TenantId], [ContractSignerId], [EmployeeId], [ExpiresUtc], [CreatedByUserId], [Channel], [SentTo])
        SELECT @TokenHash, @TenantId, @ContractSignerId, @EmployeeId, DATEADD(DAY, @ValidDays, SYSUTCDATETIME()),
               (SELECT g.[UserId] FROM [tenant].[ContractSignature] g WHERE g.[ContractSignerId] = @ContractSignerId AND g.[Party] = 'employer'),
               'copy', (SELECT [ToAddress] FROM @Email WHERE [Party] = 'employee');

    -- Sensitive: the bodies (and the link, if any) are cleared once sent.
    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode], [FromName],
                                     [AttachmentFileKey], [AttachmentName], [AttachmentContentType])
    SELECT [ToAddress], [Subject], [HtmlBody], [TextBody], 1, (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId),
           CASE WHEN [Party] = 'employee' THEN (SELECT [LegalName] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId) END,
           CASE WHEN [Attach] = 1 THEN @SignedFileKey END, CASE WHEN [Attach] = 1 THEN @FileName END,
           CASE WHEN [Attach] = 1 THEN 'application/pdf' END
    FROM @Email;

    COMMIT TRANSACTION;

    SELECT COUNT(*) AS [Queued] FROM @Email;
END;
