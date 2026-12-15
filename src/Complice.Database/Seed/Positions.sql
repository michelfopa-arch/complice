-- Roadmap #87: the positions an owner can pick for a key person, and which key person fills which blank of the
-- policy forms. No GO statements: this file is included by :r, after LawChanges.sql (the mapping goes by field code,
-- so a version added by a law change gets it too).

-- Positions. Codes are stable (tenant.KeyPerson keeps them); a withdrawn one is set to IsListed = 0, never deleted.
-- French: Québec usage, gender-neutral without point médian (GenderNeutralFrenchTests reads this table).
MERGE [rules].[Position] AS [target]
USING (VALUES
    ('owner',                  NULL, 10,  N'Owner',                                         N'Personne propriétaire'),
    ('co_owner',               NULL, 20,  N'Co-owner',                                      N'Personne copropriétaire'),
    ('president',              NULL, 30,  N'President',                                     N'Personne à la présidence'),
    ('general_manager',        NULL, 40,  N'General manager',                               N'Personne à la direction générale'),
    ('manager',                NULL, 50,  N'Manager',                                       N'Gestionnaire'),
    ('store_manager',          NULL, 60,  N'Store manager',                                 N'Gestionnaire de magasin'),
    ('restaurant_manager',     NULL, 70,  N'Restaurant manager',                            N'Gestionnaire de restaurant'),
    ('office_manager',         NULL, 80,  N'Office manager',                                N'Gestionnaire de bureau'),
    ('supervisor',             NULL, 90,  N'Supervisor',                                    N'Personne responsable de la supervision'),
    ('shift_lead',             NULL, 100, N'Shift lead',                                    N'Chef d''équipe'),
    ('kitchen_manager',        NULL, 110, N'Kitchen manager',                               N'Chef de cuisine'),
    ('hr_manager',             NULL, 120, N'Human resources manager',                       N'Responsable des ressources humaines'),
    ('health_safety',          NULL, 130, N'Health and safety coordinator',                 N'Responsable de la santé et de la sécurité'),
    ('health_safety_liaison',  'QC', 140, N'Health and safety liaison officer',             N'Agente ou agent de liaison en santé et en sécurité'),
    ('privacy_officer',        'QC', 150, N'Person in charge of personal information',      N'Personne responsable de la protection des renseignements personnels'),
    ('bookkeeper',             NULL, 160, N'Bookkeeper',                                    N'Commis comptable'),
    ('accountant_external',    NULL, 170, N'Accountant (outside the business)',             N'Comptable externe'),
    ('admin_assistant',        NULL, 180, N'Administrative assistant',                      N'Personne adjointe à l''administration'),
    ('hr_consultant_external', NULL, 190, N'Human resources consultant (outside the business)', N'Spécialiste externe en ressources humaines')
) AS [source] ([PositionCode], [JurisdictionCode], [SortOrder], [NameEn], [NameFr])
ON [target].[PositionCode] = [source].[PositionCode]
WHEN MATCHED AND EXISTS (SELECT [target].[JurisdictionCode], [target].[SortOrder], [target].[NameEn], [target].[NameFr], [target].[IsListed]
                         EXCEPT SELECT [source].[JurisdictionCode], [source].[SortOrder], [source].[NameEn], [source].[NameFr], CAST(1 AS BIT)) THEN
    UPDATE SET [JurisdictionCode] = [source].[JurisdictionCode], [SortOrder] = [source].[SortOrder],
               [NameEn] = [source].[NameEn], [NameFr] = [source].[NameFr], [IsListed] = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([PositionCode], [JurisdictionCode], [SortOrder], [NameEn], [NameFr])
    VALUES ([source].[PositionCode], [source].[JurisdictionCode], [source].[SortOrder], [source].[NameEn], [source].[NameFr])
WHEN NOT MATCHED BY SOURCE THEN
    UPDATE SET [IsListed] = 0;

-- Which key person fills a blank, on every version of the templates of both provinces (form-only metadata, like
-- IsTranslatable). The Québec action plan's liaison_name is left out: the workers name that person.
DECLARE @KeyPersonField TABLE ([FieldCode] VARCHAR(40) PRIMARY KEY, [RoleCode] VARCHAR(20) NOT NULL, [Part] VARCHAR(10) NOT NULL);
INSERT INTO @KeyPersonField VALUES
    ('signed_by_name', 'signer', 'name'),               ('signed_by_title', 'signer', 'position'),
    ('report_to_name', 'complaints', 'name'),           ('report_to_title', 'complaints', 'position'),
    ('alternate_name', 'alternate', 'name'),            ('alternate_title', 'alternate', 'position'),
    ('contact_name', 'complaints', 'name'),             ('contact_title', 'complaints', 'position'),
    ('officer_name', 'privacy_officer', 'name'),        ('officer_title', 'privacy_officer', 'position'),
    ('officer_contact', 'privacy_officer', 'contact');

UPDATE f SET [KeyPersonRole] = x.[RoleCode], [KeyPersonPart] = x.[Part]
FROM [rules].[TemplateField] f
LEFT JOIN @KeyPersonField x ON x.[FieldCode] = f.[FieldCode]
WHERE EXISTS (SELECT f.[KeyPersonRole], f.[KeyPersonPart] EXCEPT SELECT x.[RoleCode], x.[Part]);
