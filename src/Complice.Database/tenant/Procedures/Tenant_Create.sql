-- Creates the signed-in user's business with its setup answers, and links the user to it.
-- @AnswersJson: [{"q":"headcount","o":"n6_19"}, ...]. Every active question needs a valid option.
-- @HeardFrom: the optional "How did you hear about Complice?" answer (roadmap #57). An unknown code is ignored, and it
-- is not kept for a client an accountant sets up (the business itself did not sign up).
-- Returns the user, now with a TenantId.
-- @AsClient = 1: an accountant sets up a client of their practice (roadmap #24) instead; the business has no owner
-- until the accountant hands it over, and it opens for them (AppUser.CurrentClientTenantId).
-- Errors: 50020 USER_HAS_BUSINESS, 50021 JURISDICTION_NOT_OPEN, 50022 PROFILE_INCOMPLETE, 50023 NAME_REQUIRED,
--         50094 CLIENT_LIMIT, 50096 PRACTICE_REQUIRED, 50170 OPERATOR_REQUIRED.
-- @IsTest = 1 (roadmap #116): the operator's test business, only on the operator connection; not counted as a sign-up.
-- Runs before the tenant exists, so the connection has no tenant session context.
CREATE PROCEDURE [tenant].[Tenant_Create]
    @UserId           INT,
    @JurisdictionCode CHAR(2),
    @LegalName        NVARCHAR(200),
    @PreferredCulture CHAR(2),
    @AnswersJson      NVARCHAR(MAX),
    @AsClient         BIT = 0,
    @MaxClients       INT = 25,
    @HeardFrom        VARCHAR(20) = NULL,
    @IsTest           BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @IsTest = 1 AND ISNULL(CAST(SESSION_CONTEXT(N'Operator') AS INT), 0) <> 1
        THROW 50170, N'OPERATOR_REQUIRED', 1;

    SET @LegalName = LTRIM(RTRIM(@LegalName));
    IF @LegalName IS NULL OR @LegalName = N''
        THROW 50023, N'NAME_REQUIRED', 1;

    IF @AsClient = 1 OR @HeardFrom NOT IN ('search', 'ai_assistant', 'accountant', 'word_of_mouth', 'social', 'association', 'other')
        SET @HeardFrom = NULL;

    IF NOT EXISTS (SELECT 1 FROM [rules].[Jurisdiction] WHERE [JurisdictionCode] = @JurisdictionCode AND [IsActive] = 1)
        THROW 50021, N'JURISDICTION_NOT_OPEN', 1;

    -- Keep only answers that pick a valid option of an active question.
    DECLARE @Answers TABLE ([QuestionCode] VARCHAR(40) PRIMARY KEY, [OptionCode] VARCHAR(40) NOT NULL);
    INSERT INTO @Answers ([QuestionCode], [OptionCode])
    SELECT a.[q], MIN(a.[o])
    FROM OPENJSON(@AnswersJson) WITH ([q] VARCHAR(40) '$.q', [o] VARCHAR(40) '$.o') a
    JOIN [rules].[ProfileOption] o ON o.[JurisdictionCode] = @JurisdictionCode AND o.[QuestionCode] = a.[q] AND o.[OptionCode] = a.[o]
    JOIN [rules].[ProfileQuestion] q ON q.[JurisdictionCode] = o.[JurisdictionCode] AND q.[QuestionCode] = o.[QuestionCode] AND q.[IsActive] = 1
    GROUP BY a.[q];

    IF EXISTS (SELECT 1 FROM [rules].[ProfileQuestion] q
               WHERE q.[JurisdictionCode] = @JurisdictionCode AND q.[IsActive] = 1
                 AND NOT EXISTS (SELECT 1 FROM @Answers a WHERE a.[QuestionCode] = q.[QuestionCode]))
        THROW 50022, N'PROFILE_INCOMPLETE', 1;

    BEGIN TRANSACTION;

    DECLARE @PracticeId INT = (SELECT [PracticeId] FROM [auth].[Practice] WHERE [OwnerUserId] = @UserId);
    IF @AsClient = 1 AND @PracticeId IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50096, N'PRACTICE_REQUIRED', 1;
    END;
    IF @AsClient = 0 AND NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WITH (UPDLOCK, ROWLOCK) WHERE [UserId] = @UserId AND [TenantId] IS NULL)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50020, N'USER_HAS_BUSINESS', 1;
    END;

    INSERT INTO [tenant].[Tenant] ([JurisdictionCode], [LegalName], [PreferredCulture], [HeardFrom], [IsTest])
    VALUES (@JurisdictionCode, @LegalName, @PreferredCulture, @HeardFrom, ISNULL(@IsTest, 0));
    DECLARE @TenantId INT = SCOPE_IDENTITY();

    -- Roadmap #93: the business's journal starts empty (Seq 0, 32 zero bytes).
    INSERT INTO [ops].[ProofChainHead] ([TenantId], [LastSeq], [LastHash]) VALUES (@TenantId, 0, CONVERT(BINARY(32), 0x00));

    INSERT INTO [tenant].[TenantProfileAnswer] ([TenantId], [JurisdictionCode], [QuestionCode], [OptionCode], [AnsweredByUserId])
    SELECT @TenantId, @JurisdictionCode, [QuestionCode], [OptionCode], @UserId
    FROM @Answers;

    IF @AsClient = 1
    BEGIN
        EXEC [auth].[PracticeClient_Add] @PracticeId = @PracticeId, @TenantId = @TenantId, @ClientName = @LegalName,
            @AddedHow = 'created', @MaxClients = @MaxClients;
        UPDATE [auth].[AppUser] SET [CurrentClientTenantId] = @TenantId WHERE [UserId] = @UserId;
    END
    ELSE
        UPDATE [auth].[AppUser] SET [TenantId] = @TenantId, [Role] = 'owner', [CurrentClientTenantId] = NULL WHERE [UserId] = @UserId;

    IF ISNULL(@IsTest, 0) = 0
        EXEC [ops].[Usage_Count] @EventCode = 'account.created', @JurisdictionCode = @JurisdictionCode;

    COMMIT TRANSACTION;

    SELECT f.[UserId], f.[PublicId], f.[Email], f.[DisplayName], f.[TenantId], f.[PreferredCulture], f.[Role], f.[ClientName], f.[HasPractice], f.[SessionVersion]
    FROM [auth].[fn_SignedInUser](@UserId) f;
END;
