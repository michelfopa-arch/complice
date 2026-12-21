-- An employee signs one policy through their link (AD-7). Inserts the acknowledgment, with the link used
-- (SigningTokenId, roadmap #87). Runs on a connection for the token's business.
-- A per-person link (token AdoptedPolicyId NULL) signs @AdoptedPolicyId, which must be pending for the token's own
-- employee (tenant.fn_PendingSignatures): a changed form cannot sign another person's or another business's policy.
-- The link is used up only when nothing is left pending for that employee. A one-policy link made before #87 signs
-- its own policy as before and is used up at once (@AdoptedPolicyId, if given, must be that policy).
-- @ShownHash: the hash of the text the page showed. When it differs from @DocumentHash (the text as it is now, for
-- example the business changed its name while the person was reading), nothing is inserted.
-- Returns Result: 'signed'; 'already' when this employee's signature of that policy already counts (another tab),
-- nothing inserted; 'changed' when the text changed, nothing inserted.
-- Errors: 50053 SIGNING_LINK_INVALID (unknown, used, expired, for another business, archived employee, a policy not
-- in force or not this person's), 50023 NAME_REQUIRED, 50054 QUIZ_NOT_PASSED (an answer is missing or wrong).
-- @EmployerSignedIn (roadmap #93): 1 when the signing browser is also signed in to Complice as a user of this business;
-- kept only in the journal entry ('policy.signed').
-- @NameEntry (NH-05): 'typed' or 'kept' (typed on an earlier policy of this link and kept); anything else is stored NULL.
-- @QuizAnswers: JSON object of question code to choice code, for example {"online":"a"}.
-- The questions and the answers given are kept with the signature, in the language read.
CREATE PROCEDURE [tenant].[Acknowledgment_Sign]
    @TenantId        INT,
    @TokenHash       BINARY(32),
    @TypedName       NVARCHAR(200),
    @Culture         CHAR(2),
    @DocumentHash    BINARY(32),
    @IpAddress       VARCHAR(45)    = NULL,
    @UserAgent       NVARCHAR(500)  = NULL,
    @QuizAnswers     NVARCHAR(4000) = NULL,
    @AdoptedPolicyId INT            = NULL,
    @ShownHash       BINARY(32)     = NULL,
    @EmployerSignedIn BIT           = NULL,
    @NameEntry       VARCHAR(5)     = NULL,
    -- Roadmap #93, slice 3: the receipt email to the person, queued with the signature when they have an address. The
    -- receipt PDF is attached when the email is sent (EmailOutboxWorker), built from this signature: no copy is stored.
    @ReceiptSubject  NVARCHAR(400)  = NULL,
    @ReceiptHtml     NVARCHAR(MAX)  = NULL,
    @ReceiptText     NVARCHAR(MAX)  = NULL,
    @ReceiptFromName NVARCHAR(200)  = NULL,
    @ReceiptFileName NVARCHAR(200)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @TypedName = LTRIM(RTRIM(@TypedName));
    IF @TypedName IS NULL OR @TypedName = N''
        THROW 50023, N'NAME_REQUIRED', 1;
    IF @QuizAnswers IS NULL OR ISJSON(@QuizAnswers) = 0
        SET @QuizAnswers = N'{}';

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @SigningTokenId INT, @EmployeeId INT, @LinkPolicyId INT;

    BEGIN TRANSACTION;

    -- UPDLOCK: two tabs posting through the same link sign one after the other, never the same policy twice.
    SELECT @SigningTokenId = [SigningTokenId], @EmployeeId = [EmployeeId], @LinkPolicyId = [AdoptedPolicyId]
    FROM [auth].[SigningToken] WITH (UPDLOCK, ROWLOCK)
    WHERE [TokenHash] = @TokenHash AND [TenantId] = @TenantId AND [UsedUtc] IS NULL AND [ExpiresUtc] > @Now;

    IF @SigningTokenId IS NULL OR NOT EXISTS
        (SELECT 1 FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [IsArchived] = 0)
       OR (@LinkPolicyId IS NOT NULL AND @AdoptedPolicyId IS NOT NULL AND @AdoptedPolicyId <> @LinkPolicyId)
       OR (@LinkPolicyId IS NULL AND @AdoptedPolicyId IS NULL)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50053, N'SIGNING_LINK_INVALID', 1;
    END;

    IF @LinkPolicyId IS NOT NULL
    BEGIN
        SET @AdoptedPolicyId = @LinkPolicyId;
        IF NOT EXISTS (SELECT 1 FROM [tenant].[fn_PoliciesInForce](@TenantId) WHERE [AdoptedPolicyId] = @AdoptedPolicyId)
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50053, N'SIGNING_LINK_INVALID', 1;
        END;
    END
    ELSE IF NOT EXISTS (SELECT 1 FROM [tenant].[fn_PendingSignatures](@TenantId)
                        WHERE [EmployeeId] = @EmployeeId AND [AdoptedPolicyId] = @AdoptedPolicyId)
    BEGIN
        ROLLBACK TRANSACTION;
        IF EXISTS (SELECT 1 FROM [tenant].[fn_SignaturesInForce](@TenantId)
                   WHERE [EmployeeId] = @EmployeeId AND [AdoptedPolicyId] = @AdoptedPolicyId)
        BEGIN
            SELECT 'already' AS [Result];
            RETURN;
        END;
        THROW 50053, N'SIGNING_LINK_INVALID', 1;
    END;

    IF @ShownHash IS NOT NULL AND @ShownHash <> @DocumentHash
    BEGIN
        ROLLBACK TRANSACTION;
        SELECT 'changed' AS [Result];
        RETURN;
    END;

    -- An own policy (roadmap #40) has no template, so no quiz: @TemplateCode stays NULL.
    DECLARE @JurisdictionCode CHAR(2), @TemplateCode VARCHAR(60);
    SELECT @JurisdictionCode = tn.[JurisdictionCode], @TemplateCode = t.[TemplateCode]
    FROM [tenant].[AdoptedPolicy] ap
    JOIN [tenant].[Tenant] tn ON tn.[TenantId] = ap.[TenantId]
    LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = ap.[TemplateVersionId]
    LEFT JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
    WHERE ap.[TenantId] = @TenantId AND ap.[AdoptedPolicyId] = @AdoptedPolicyId;

    DECLARE @Given TABLE ([QuestionCode] NVARCHAR(4000), [ChoiceCode] NVARCHAR(4000));
    INSERT INTO @Given SELECT [key], CAST([value] AS NVARCHAR(4000)) FROM OPENJSON(@QuizAnswers) WHERE [type] = 1;

    IF EXISTS (SELECT 1 FROM [rules].[PolicyQuestion] q
               WHERE q.[JurisdictionCode] = @JurisdictionCode AND q.[TemplateCode] = @TemplateCode
                 AND NOT EXISTS (SELECT 1 FROM @Given g
                                 JOIN [rules].[PolicyQuestionChoice] c
                                   ON c.[JurisdictionCode] = q.[JurisdictionCode] AND c.[TemplateCode] = q.[TemplateCode]
                                  AND c.[QuestionCode] = q.[QuestionCode] AND c.[ChoiceCode] = g.[ChoiceCode] AND c.[IsCorrect] = 1
                                 WHERE g.[QuestionCode] = q.[QuestionCode]))
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50054, N'QUIZ_NOT_PASSED', 1;
    END;

    -- NULL when the policy has no quiz (FOR JSON returns nothing for no rows).
    DECLARE @QuizJson NVARCHAR(4000) =
        (SELECT CASE @Culture WHEN 'fr' THEN q.[PromptFr] ELSE q.[PromptEn] END AS [question],
                CASE @Culture WHEN 'fr' THEN c.[TextFr] ELSE c.[TextEn] END AS [answer]
         FROM [rules].[PolicyQuestion] q
         JOIN [rules].[PolicyQuestionChoice] c
           ON c.[JurisdictionCode] = q.[JurisdictionCode] AND c.[TemplateCode] = q.[TemplateCode]
          AND c.[QuestionCode] = q.[QuestionCode] AND c.[IsCorrect] = 1
         WHERE q.[JurisdictionCode] = @JurisdictionCode AND q.[TemplateCode] = @TemplateCode
         ORDER BY q.[SortOrder]
         FOR JSON PATH);

    DECLARE @UsageDetail VARCHAR(60) = ISNULL(@TemplateCode, 'own');

    INSERT INTO [tenant].[Acknowledgment] ([TenantId], [EmployeeId], [AdoptedPolicyId], [SignedUtc], [TypedName], [Culture], [DocumentHash], [IpAddress], [UserAgent], [QuizJson], [SigningTokenId], [NameEntry])
    VALUES (@TenantId, @EmployeeId, @AdoptedPolicyId, @Now, @TypedName, @Culture, @DocumentHash, @IpAddress, LEFT(@UserAgent, 500), @QuizJson, @SigningTokenId,
            CASE WHEN @NameEntry IN ('typed', 'kept') THEN @NameEntry END);
    DECLARE @AcknowledgmentId INT = CAST(SCOPE_IDENTITY() AS INT);

    EXEC [ops].[Usage_Count] @EventCode = 'ack.signed', @JurisdictionCode = @JurisdictionCode, @Detail = @UsageDetail;

    IF @LinkPolicyId IS NOT NULL
        UPDATE [auth].[SigningToken] SET [UsedUtc] = @Now WHERE [SigningTokenId] = @SigningTokenId;
    ELSE IF NOT EXISTS (SELECT 1 FROM [tenant].[fn_PendingSignatures](@TenantId) WHERE [EmployeeId] = @EmployeeId)
        AND NOT EXISTS (SELECT 1 FROM [tenant].[fn_PendingTrainings](@TenantId) WHERE [EmployeeId] = @EmployeeId)   -- roadmap #39
    BEGIN
        -- Nothing left to sign or to take: the per-person link is used up. Counted with how many were signed through it.
        UPDATE [auth].[SigningToken] SET [UsedUtc] = @Now WHERE [SigningTokenId] = @SigningTokenId;
        DECLARE @SignedThrough INT =
            (SELECT COUNT(*) FROM [tenant].[Acknowledgment] WHERE [TenantId] = @TenantId AND [SigningTokenId] = @SigningTokenId);
        DECLARE @DoneDetail VARCHAR(60) = CASE WHEN @SignedThrough >= 9 THEN '9+' ELSE CAST(@SignedThrough AS VARCHAR(2)) END;
        EXEC [ops].[Usage_Count] @EventCode = 'sign.link_done', @JurisdictionCode = @JurisdictionCode, @Detail = @DoneDetail;
    END;

    -- Roadmap #93: the journal entry, with the fingerprint of the signature, the version and language signed, how the
    -- link reached the person (its Channel), and whether the employer's account was open in the signing browser.
    DECLARE @LogDetail NVARCHAR(400) =
        (SELECT CONCAT(ISNULL(t.[TemplateCode], 'own'), N' v' + v.[VersionLabel], N' ', @Culture, N' ' + s.[Channel])
         FROM [tenant].[AdoptedPolicy] ap
         LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = ap.[TemplateVersionId]
         LEFT JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
         LEFT JOIN [auth].[SigningToken] s ON s.[SigningTokenId] = @SigningTokenId
         WHERE ap.[TenantId] = @TenantId AND ap.[AdoptedPolicyId] = @AdoptedPolicyId);
    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'policy.signed', @ActorEmployeeId = @EmployeeId,
        @SubjectKind = 'adopted_policy', @SubjectId = @AdoptedPolicyId, @EmployeeId = @EmployeeId, @Detail = @LogDetail,
        @RecordKind = 'acknowledgment', @RecordId = @AcknowledgmentId, @EmployerSignedIn = @EmployerSignedIn;

    IF @ReceiptSubject IS NOT NULL
        INSERT INTO [ops].[EmailOutbox] ([ToAddress], [Subject], [HtmlBody], [TextBody], [IsSensitive], [JurisdictionCode], [FromName],
                                         [AttachmentFileKey], [AttachmentName], [AttachmentContentType])
        SELECT e.[Email], @ReceiptSubject, @ReceiptHtml, @ReceiptText, 0, @JurisdictionCode, @ReceiptFromName,
               CONCAT(N'proof-receipt/', @TenantId, N'/', @AcknowledgmentId), ISNULL(@ReceiptFileName, N'receipt.pdf'), 'application/pdf'
        FROM [tenant].[Employee] e
        JOIN [tenant].[Tenant] tn ON tn.[TenantId] = e.[TenantId] AND tn.[IsTest] = 0   -- the two test businesses email nobody
        WHERE e.[TenantId] = @TenantId AND e.[EmployeeId] = @EmployeeId AND e.[Email] IS NOT NULL;

    COMMIT TRANSACTION;

    SELECT 'signed' AS [Result];
END;
