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
             ('unionized', 'no'), ('ai_hiring', 'no'), ('vehicles_equipment', 'no'), ('subcontractors', 'no')) AS [source] ([QuestionCode], [OptionCode])
WHERE NOT EXISTS (SELECT 1 FROM [tenant].[TenantProfileAnswer] x WHERE x.[TenantId] = 1 AND x.[QuestionCode] = [source].[QuestionCode]);

EXEC sp_set_session_context @key = N'TenantId', @value = NULL;

IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WHERE [Email] = N'sophie@example.com')
BEGIN
    INSERT INTO [auth].[AppUser] ([Email], [DisplayName], [TenantId], [PreferredCulture])
    VALUES (N'sophie@example.com', N'Sophie Tremblay', 1, 'en');
END;

-- Bistro Lumière's records: most obligations done, the harassment policy and program due for their yearly review,
-- and five still to do (health and safety program, violence program, committee, pay equity, accessibility report).
EXEC sp_set_session_context @key = N'TenantId', @value = 1;

IF NOT EXISTS (SELECT 1 FROM [tenant].[ObligationEvidence] WHERE [TenantId] = 1)
BEGIN
    INSERT INTO [tenant].[ObligationEvidence] ([TenantId], [ObligationId], [IsDone], [CompletedOn], [Note], [RecordedByUserId])
    SELECT 1, o.[ObligationId], 1, v.[CompletedOn], v.[Note], u.[UserId]
    FROM (VALUES
        ('ohs_policy',            CAST('2026-01-15' AS DATE), N'Signed by Sophie, posted by the staff room door.'),
        ('violence_policy',       CAST('2026-01-15' AS DATE), NULL),
        ('harassment_policy',     CAST('2025-11-01' AS DATE), N'Posted by the staff room door.'),
        ('harassment_program',    CAST('2025-11-01' AS DATE), N'Program binder in the office.'),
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

-- Bistro Lumière's employees, an adopted harassment policy, and two of four signatures.
-- The document hashes are placeholders (zeros): real ones are computed by the app when someone signs.
EXEC sp_set_session_context @key = N'TenantId', @value = 1;

INSERT INTO [tenant].[Employee] ([TenantId], [FullName], [Email], [JobTitle], [PreferredCulture])
SELECT 1, v.[FullName], v.[Email], v.[JobTitle], v.[Culture]
FROM (VALUES
    (N'Marc Dubois',  N'marc@example.com',  N'Kitchen manager', 'fr'),
    (N'Julie Roy',    N'julie@example.com', N'Server',          'fr'),
    (N'Amir Haddad',  N'amir@example.com',  N'Cook',            'en'),
    (N'Grace Okafor', NULL,                 N'Dishwasher',      'en')
) AS v ([FullName], [Email], [JobTitle], [Culture])
WHERE NOT EXISTS (SELECT 1 FROM [tenant].[Employee] x WHERE x.[TenantId] = 1 AND x.[FullName] = v.[FullName]);

IF NOT EXISTS (SELECT 1 FROM [tenant].[AdoptedPolicy] WHERE [TenantId] = 1)
BEGIN
    INSERT INTO [tenant].[AdoptedPolicy] ([TenantId], [TemplateVersionId], [ValuesJson], [AdoptedOn], [AdoptedByUserId])
    SELECT 1, v.[TemplateVersionId],
           N'{"report_to_name":"Sophie Tremblay","report_to_title":"Owner","alternate_name":"Marc Dubois","alternate_title":"Kitchen manager","signed_by_name":"Sophie Tremblay","signed_by_title":"Owner","business_name":"Bistro Lumière"}',
           '2026-12-01', u.[UserId]
    FROM [rules].[TemplateVersion] v
    JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId] AND t.[JurisdictionCode] = 'ON' AND t.[TemplateCode] = 'harassment_policy'
    JOIN [auth].[AppUser] u ON u.[Email] = N'sophie@example.com'
    WHERE v.[VersionLabel] = '2026.1';

    INSERT INTO [tenant].[Acknowledgment] ([TenantId], [EmployeeId], [AdoptedPolicyId], [SignedUtc], [TypedName], [Culture], [DocumentHash])
    SELECT 1, e.[EmployeeId], a.[AdoptedPolicyId], '2026-12-02 14:30', e.[FullName], e.[PreferredCulture], 0x00
    FROM [tenant].[Employee] e
    CROSS JOIN (SELECT MAX([AdoptedPolicyId]) AS [AdoptedPolicyId] FROM [tenant].[AdoptedPolicy] WHERE [TenantId] = 1) a
    WHERE e.[TenantId] = 1 AND e.[FullName] IN (N'Marc Dubois', N'Amir Haddad');
END;

EXEC sp_set_session_context @key = N'TenantId', @value = NULL;
