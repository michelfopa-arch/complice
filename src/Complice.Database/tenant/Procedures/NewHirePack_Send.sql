-- Emails a new employee their pack in one message: the link to the employment standards poster (Ontario) or to
-- workers' rights (Québec), and one signing link for every policy they have to sign (roadmap #87, AD-9).
-- Records 'pack_sent' for today, and 'esa_poster_link' too for an Ontario business: the email links to the poster, and
-- the owner confirms later that it was given (NH-04). The Québec pack links to the CNESST page on workers' rights,
-- which is not a required step. @TokenHash: the token behind the per-person link in the
-- email (Channel 'email', SentTo the address), made only when something is pending. Earlier unused emailed links
-- of the employee stop working. Returns the number of policies pending.
-- Errors: 50073 NEW_HIRE_INVALID (unknown or archived employee, or no email), 50060 PLAN_REQUIRED.
CREATE PROCEDURE [tenant].[NewHirePack_Send]
    @TenantId    INT,
    @ActorUserId INT,
    @EmployeeId  INT,
    @Subject     NVARCHAR(400),
    @HtmlBody    NVARCHAR(MAX),
    @TextBody    NVARCHAR(MAX),
    @TokenHash   BINARY(32),
    @ValidDays   INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Email NVARCHAR(256) =
        (SELECT [Email] FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [IsArchived] = 0);
    IF @Email IS NULL
        THROW 50073, N'NEW_HIRE_INVALID', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    DECLARE @Pending INT = (SELECT COUNT(*) FROM [tenant].[fn_PendingSignatures](@TenantId) WHERE [EmployeeId] = @EmployeeId);

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @Today DATE = [rules].[fn_Today]();

    BEGIN TRANSACTION;

    IF @Pending > 0
    BEGIN
        UPDATE [auth].[SigningToken] SET [ExpiresUtc] = DATEADD(SECOND, -1, @Now)
        WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [IsShownLink] = 0 AND [UsedUtc] IS NULL AND [ExpiresUtc] > @Now;

        INSERT INTO [auth].[SigningToken] ([TokenHash], [TenantId], [EmployeeId], [AdoptedPolicyId], [ExpiresUtc], [CreatedByUserId], [Channel], [SentTo])
        VALUES (@TokenHash, @TenantId, @EmployeeId, NULL, DATEADD(DAY, @ValidDays, @Now), @ActorUserId, 'email', @Email);
    END;

    -- Sensitive: the link lets anyone holding it sign, so the body is cleared once sent.
    INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode], [FromName])
    VALUES (@Email, @Subject, @HtmlBody, @TextBody, 1, (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId),
            (SELECT [LegalName] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId));

    INSERT INTO [tenant].[NewHireStep] ([TenantId], [EmployeeId], [StepCode], [DoneOn], [RecordedByUserId])
    SELECT @TenantId, @EmployeeId, s.[StepCode], @Today, @ActorUserId
    FROM (VALUES ('pack_sent'), ('esa_poster_link')) s ([StepCode])
    WHERE s.[StepCode] = 'pack_sent'
       OR EXISTS (SELECT 1 FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [JurisdictionCode] = 'ON');

    -- Roadmap #93: the journal records the signing link the pack carries (none when nothing is pending).
    IF @Pending > 0
    BEGIN
        DECLARE @LogDetail NVARCHAR(400) = CONCAT(N'email ', @Pending);
        EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'link.sent', @ActorUserId = @ActorUserId,
            @SubjectKind = 'employee', @SubjectId = @EmployeeId, @EmployeeId = @EmployeeId, @Detail = @LogDetail;
    END;

    COMMIT TRANSACTION;

    SELECT @Pending AS [Links];
END;
