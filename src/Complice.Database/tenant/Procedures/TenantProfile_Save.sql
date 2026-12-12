-- Changes the business name and its setup answers. Same answer rules as Tenant_Create.
-- Errors: 50022 PROFILE_INCOMPLETE, 50023 NAME_REQUIRED, 50024 TENANT_NOT_FOUND.
CREATE PROCEDURE [tenant].[TenantProfile_Save]
    @TenantId    INT,
    @ActorUserId INT,
    @LegalName   NVARCHAR(200),
    @AnswersJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @LegalName = LTRIM(RTRIM(@LegalName));
    IF @LegalName IS NULL OR @LegalName = N''
        THROW 50023, N'NAME_REQUIRED', 1;

    DECLARE @JurisdictionCode CHAR(2) =
        (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [IsArchived] = 0);
    IF @JurisdictionCode IS NULL
        THROW 50024, N'TENANT_NOT_FOUND', 1;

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

    UPDATE [tenant].[Tenant] SET [LegalName] = @LegalName WHERE [TenantId] = @TenantId;
    -- The accountant's list shows the name without opening each business (roadmap #24).
    UPDATE [auth].[PracticeClient] SET [ClientName] = @LegalName WHERE [TenantId] = @TenantId AND [RemovedUtc] IS NULL;

    -- Only changed answers get a new date and author.
    UPDATE x SET [OptionCode] = a.[OptionCode], [AnsweredUtc] = SYSUTCDATETIME(), [AnsweredByUserId] = @ActorUserId
    FROM [tenant].[TenantProfileAnswer] x
    JOIN @Answers a ON a.[QuestionCode] = x.[QuestionCode]
    WHERE x.[TenantId] = @TenantId AND x.[OptionCode] <> a.[OptionCode];

    INSERT INTO [tenant].[TenantProfileAnswer] ([TenantId], [JurisdictionCode], [QuestionCode], [OptionCode], [AnsweredByUserId])
    SELECT @TenantId, @JurisdictionCode, a.[QuestionCode], a.[OptionCode], @ActorUserId
    FROM @Answers a
    WHERE NOT EXISTS (SELECT 1 FROM [tenant].[TenantProfileAnswer] x WHERE x.[TenantId] = @TenantId AND x.[QuestionCode] = a.[QuestionCode]);

    COMMIT TRANSACTION;
END;
