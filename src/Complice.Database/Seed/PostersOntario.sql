-- Ontario posters and documents to post in the workplace (rules.Poster). Safe to run again.
DECLARE @Posters NVARCHAR(400) = N'https://www.ontario.ca/page/posters-required-workplace';

MERGE [rules].[Poster] AS target
USING (VALUES
    ('ohs_poster', 'ohs_poster', NULL, 10,
        N'Health and safety poster', N'Affiche sur la santé et la sécurité',
        N'The ministry''s "Health & Safety at Work: Prevention Starts Here" poster, where workers can see it. Post it in English and in the language most workers use, if different. A readily accessible electronic copy also counts.',
        N'L''affiche du ministère « Santé et sécurité au travail : La prévention commence ici », là où les travailleurs peuvent la voir. Affichez-la en anglais et dans la langue de la majorité des travailleurs, si elle est différente. Une copie électronique facilement accessible compte aussi.',
        @Posters, NULL),
    ('ohs_act', 'ohs_poster', NULL, 20,
        N'Copy of the Occupational Health and Safety Act', N'Copie de la Loi sur la santé et la sécurité au travail',
        N'A copy of the Act where workers can see it, or a readily accessible electronic copy.',
        N'Une copie de la Loi là où les travailleurs peuvent la voir, ou une copie électronique facilement accessible.',
        N'https://www.ontario.ca/laws/statute/90o01', N'https://www.ontario.ca/fr/lois/loi/90o01'),
    ('ohs_policy_posted', 'ohs_policy', NULL, 30,
        N'Your health and safety policy', N'Votre politique de santé et de sécurité',
        N'With more than 5 workers, post your written health and safety policy in the workplace.',
        N'Avec plus de 5 travailleurs, affichez votre politique écrite de santé et de sécurité au travail.',
        NULL, NULL),
    ('violence_policy_posted', 'violence_policy', 'ohs_policy', 40,
        N'Your workplace violence policy', N'Votre politique sur la violence au travail',
        N'With more than 5 workers, post your workplace violence policy in the workplace.',
        N'Avec plus de 5 travailleurs, affichez votre politique sur la violence au travail.',
        NULL, NULL),
    ('harassment_policy_posted', 'harassment_policy', 'ohs_policy', 50,
        N'Your workplace harassment policy', N'Votre politique sur le harcèlement au travail',
        N'With more than 5 workers, post your workplace harassment policy in the workplace.',
        N'Avec plus de 5 travailleurs, affichez votre politique sur le harcèlement au travail.',
        NULL, NULL),
    ('jhsc_members', 'jhsc', NULL, 60,
        N'Names of the health and safety committee members', N'Noms des membres du comité de santé et de sécurité',
        N'Post the names and work locations of the joint health and safety committee members where workers can see them.',
        N'Affichez le nom et le lieu de travail des membres du comité mixte sur la santé et la sécurité là où les travailleurs peuvent les voir.',
        NULL, NULL),
    ('form_82', 'first_aid', NULL, 70,
        N'"In Case of Injury at Work" poster (WSIB Form 82)', N'Affiche « En cas de lésion au travail » (formulaire 82 de la CSPAAT)',
        N'If your business is covered by WSIB, post WSIB''s Form 82 where workers can see it.',
        N'Si votre entreprise est couverte par la CSPAAT, affichez le formulaire 82 de la CSPAAT là où les travailleurs peuvent le voir.',
        N'https://www.wsib.ca/en/firstaid', NULL),
    ('esa_poster', 'esa_poster', NULL, 80,
        N'Employment standards poster', N'Affiche sur les normes d''emploi',
        N'Post the latest "Employment Standards in Ontario" poster where employees can see it, and give each employee a copy within 30 days of hiring.',
        N'Affichez la plus récente affiche « Les normes d''emploi en Ontario » là où les employés peuvent la voir, et remettez-en une copie à chaque employé dans les 30 jours suivant son embauche.',
        @Posters, NULL)
) AS source ([PosterCode], [ObligationCode], [AlsoNeedsObligationCode], [SortOrder], [TitleEn], [TitleFr], [HintEn], [HintFr], [SourceUrlEn], [SourceUrlFr])
ON target.[JurisdictionCode] = 'ON' AND target.[PosterCode] = source.[PosterCode]
WHEN MATCHED THEN UPDATE SET
    [ObligationCode] = source.[ObligationCode], [AlsoNeedsObligationCode] = source.[AlsoNeedsObligationCode], [SortOrder] = source.[SortOrder],
    [TitleEn] = source.[TitleEn], [TitleFr] = source.[TitleFr], [HintEn] = source.[HintEn], [HintFr] = source.[HintFr],
    [SourceUrlEn] = source.[SourceUrlEn], [SourceUrlFr] = source.[SourceUrlFr]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([JurisdictionCode], [PosterCode], [ObligationCode], [AlsoNeedsObligationCode], [SortOrder], [TitleEn], [TitleFr], [HintEn], [HintFr], [SourceUrlEn], [SourceUrlFr])
    VALUES ('ON', source.[PosterCode], source.[ObligationCode], source.[AlsoNeedsObligationCode], source.[SortOrder], source.[TitleEn], source.[TitleFr],
            source.[HintEn], source.[HintFr], source.[SourceUrlEn], source.[SourceUrlFr])
WHEN NOT MATCHED BY SOURCE AND target.[JurisdictionCode] = 'ON' THEN DELETE;
