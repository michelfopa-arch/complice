-- Test data for the laptops only (SeedTestData = 1). Fictional business and people.
-- No GO statements: this file is included by :r inside an IF block.

-- Row-Level Security hides tenant rows unless the session names the tenant,
-- so name tenant 1 before checking whether it exists.
EXEC sp_set_session_context @key = N'TenantId', @value = 1;

IF NOT EXISTS (SELECT 1 FROM [tenant].[Tenant] WHERE [TenantId] = 1)
BEGIN
    SET IDENTITY_INSERT [tenant].[Tenant] ON;
    INSERT INTO [tenant].[Tenant] ([TenantId], [PublicId], [JurisdictionCode], [LegalName], [PreferredCulture])
    VALUES (1, '11111111-1111-1111-1111-111111111111', 'ON', N'Bistro Lumière', 'en');
    SET IDENTITY_INSERT [tenant].[Tenant] OFF;
END;

-- Bistro Lumière's setup answers: a restaurant with 20 to 24 employees, all in Ontario.
INSERT INTO [tenant].[TenantProfileAnswer] ([TenantId], [JurisdictionCode], [QuestionCode], [OptionCode])
SELECT 1, 'ON', [source].[QuestionCode], [source].[OptionCode]
FROM (VALUES ('all_in_province', 'yes'), ('headcount', 'n20_24'), ('sector', 'food'),
             ('unionized', 'no'), ('ai_hiring', 'no'), ('vehicles_equipment', 'no')) AS [source] ([QuestionCode], [OptionCode])
WHERE NOT EXISTS (SELECT 1 FROM [tenant].[TenantProfileAnswer] x WHERE x.[TenantId] = 1 AND x.[QuestionCode] = [source].[QuestionCode]);

EXEC sp_set_session_context @key = N'TenantId', @value = NULL;

IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WHERE [Email] = N'sophie@example.com')
BEGIN
    INSERT INTO [auth].[AppUser] ([Email], [DisplayName], [TenantId], [PreferredCulture])
    VALUES (N'sophie@example.com', N'Sophie Tremblay', 1, 'en');
END;

-- Bistro Lumière's records: most obligations done, the harassment policy due for its yearly review,
-- and three still to do (committee, pay equity, accessibility report).
EXEC sp_set_session_context @key = N'TenantId', @value = 1;

IF NOT EXISTS (SELECT 1 FROM [tenant].[ObligationEvidence] WHERE [TenantId] = 1)
BEGIN
    INSERT INTO [tenant].[ObligationEvidence] ([TenantId], [ObligationId], [IsDone], [CompletedOn], [Note], [RecordedByUserId])
    SELECT 1, o.[ObligationId], 1, v.[CompletedOn], v.[Note], u.[UserId]
    FROM (VALUES
        ('ohs_policy',            CAST('2026-01-15' AS DATE), N'Signed by Sophie, posted by the staff room door.'),
        ('violence_policy',       CAST('2026-01-15' AS DATE), NULL),
        ('harassment_policy',     CAST('2025-11-01' AS DATE), N'Program binder in the office.'),
        ('ohs_poster',            CAST('2025-03-10' AS DATE), NULL),
        ('awareness_training',    CAST('2025-03-10' AS DATE), N'All staff completed the ministry e-learning. Certificates in the binder.'),
        ('first_aid',             CAST('2025-06-01' AS DATE), N'Marc and Julie certified.'),
        ('wsib_registration',     CAST('2019-05-01' AS DATE), NULL),
        ('esa_poster',            CAST('2025-03-10' AS DATE), NULL),
        ('aoda_customer_service', CAST('2025-04-20' AS DATE), NULL)
    ) AS v ([Code], [CompletedOn], [Note])
    JOIN [rules].[Obligation] o ON o.[JurisdictionCode] = 'ON' AND o.[ObligationCode] = v.[Code]
        AND o.[EffectiveFrom] <= v.[CompletedOn] AND (o.[EffectiveTo] IS NULL OR o.[EffectiveTo] > v.[CompletedOn])
    JOIN [auth].[AppUser] u ON u.[Email] = N'sophie@example.com';
END;

EXEC sp_set_session_context @key = N'TenantId', @value = NULL;
