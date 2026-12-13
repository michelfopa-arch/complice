-- An employee signs through their link. Inserts the acknowledgment (AD-7) and uses up the link.
-- Runs on a connection for the token's business. Errors: 50053 SIGNING_LINK_INVALID (unknown, used,
-- expired, for another business, or for a policy replaced by a newer adoption), 50023 NAME_REQUIRED,
-- 50054 QUIZ_NOT_PASSED (the policy has a quiz and an answer is missing or wrong).
-- @QuizAnswers: JSON object of question code to choice code, for example {"online":"a"}.
-- The questions and the answers given are kept with the signature, in the language read.
CREATE PROCEDURE [tenant].[Acknowledgment_Sign]
    @TenantId     INT,
    @TokenHash    BINARY(32),
    @TypedName    NVARCHAR(200),
    @Culture      CHAR(2),
    @DocumentHash BINARY(32),
    @IpAddress    VARCHAR(45)    = NULL,
    @UserAgent    NVARCHAR(500)  = NULL,
    @QuizAnswers  NVARCHAR(4000) = NULL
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
    DECLARE @SigningTokenId INT, @EmployeeId INT, @AdoptedPolicyId INT;

    BEGIN TRANSACTION;

    SELECT @SigningTokenId = [SigningTokenId], @EmployeeId = [EmployeeId], @AdoptedPolicyId = [AdoptedPolicyId]
    FROM [auth].[SigningToken] WITH (UPDLOCK, ROWLOCK)
    WHERE [TokenHash] = @TokenHash AND [TenantId] = @TenantId AND [UsedUtc] IS NULL AND [ExpiresUtc] > @Now;

    IF @SigningTokenId IS NULL OR NOT EXISTS
        (SELECT 1 FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [IsArchived] = 0)
       OR NOT EXISTS (SELECT 1 FROM [tenant].[fn_PoliciesInForce](@TenantId) WHERE [AdoptedPolicyId] = @AdoptedPolicyId)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50053, N'SIGNING_LINK_INVALID', 1;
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

    INSERT INTO [tenant].[Acknowledgment] ([TenantId], [EmployeeId], [AdoptedPolicyId], [SignedUtc], [TypedName], [Culture], [DocumentHash], [IpAddress], [UserAgent], [QuizJson])
    VALUES (@TenantId, @EmployeeId, @AdoptedPolicyId, @Now, @TypedName, @Culture, @DocumentHash, @IpAddress, LEFT(@UserAgent, 500), @QuizJson);

    UPDATE [auth].[SigningToken] SET [UsedUtc] = @Now WHERE [SigningTokenId] = @SigningTokenId;

    EXEC [ops].[Usage_Count] @EventCode = 'ack.signed', @JurisdictionCode = @JurisdictionCode, @Detail = @UsageDetail;

    COMMIT TRANSACTION;
END;
