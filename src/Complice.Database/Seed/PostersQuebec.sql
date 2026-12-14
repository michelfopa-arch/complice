-- Québec notices and documents to post or make available in the workplace (rules.Poster, roadmap #30).
-- Checked against cnesst.gouv.qc.ca in December 2026. Information, not legal advice. Safe to run again.
-- Québec has no labour standards poster to put up or hand out, unlike Ontario.
DECLARE @QcFirstAidTraining NVARCHAR(400) = N'https://www.cnesst.gouv.qc.ca/fr/prevention-securite/secourisme-en-milieu-travail/formation-secourisme-en-milieu-travail';
DECLARE @QcFirstAidTrainingEn NVARCHAR(400) = N'https://www.cnesst.gouv.qc.ca/en/prevention-and-safety/first-aid-workplace/first-aid-workplace-training';

MERGE [rules].[Poster] AS target
USING (VALUES
    ('first_aiders', 'first_aid', NULL, 10,
        N'Names of the first aiders', N'Nom des secouristes',
        N'Post the names of the trained first aiders in a visible place, and keep the list current when people or shifts change.',
        N'Affichez le nom des secouristes formés dans un lieu visible, et tenez la liste à jour quand les personnes ou les quarts changent.',
        @QcFirstAidTrainingEn, @QcFirstAidTraining),
    ('first_aid_signs', 'first_aid', NULL, 20,
        N'Signs to the first aid kits', N'Affichage des trousses de premiers secours',
        N'Use signs so that everyone can quickly find the first aid kits and any other first aid equipment.',
        N'Utilisez un affichage qui permet à tout le monde de trouver rapidement les trousses et tout autre équipement de premiers secours.',
        N'https://www.legisquebec.gouv.qc.ca/en/document/cr/A-3.001,%20r.%2010', N'https://www.legisquebec.gouv.qc.ca/fr/document/rc/A-3.001,%20r.%2010'),
    ('harassment_policy_available', 'harassment_policy', NULL, 30,
        N'Your harassment prevention policy', N'Votre politique de prévention du harcèlement',
        N'The policy must be available to all employees. Post it where they can see it, or keep it where everyone can read it, such as a shared folder.',
        N'La politique doit être disponible pour tout le personnel. Affichez-la là où il peut la voir, ou gardez-la là où tout le monde peut la lire, comme un dossier partagé.',
        NULL, NULL),
    ('pay_equity_results', 'pay_equity', NULL, 40,
        N'Results of your pay equity work', N'Résultats de vos travaux d''équité salariale',
        N'When you finish the pay equity exercise, or the evaluation of its maintenance every 5 years, post the results for 60 days where employees can see them.',
        N'Quand vous terminez l''exercice d''équité salariale, ou l''évaluation de son maintien tous les 5 ans, affichez-en les résultats pendant 60 jours là où le personnel peut les voir.',
        NULL, N'https://www.cnesst.gouv.qc.ca/fr/equite-salariale/votre-droit-lequite-salariale')
) AS source ([PosterCode], [ObligationCode], [AlsoNeedsObligationCode], [SortOrder], [TitleEn], [TitleFr], [HintEn], [HintFr], [SourceUrlEn], [SourceUrlFr])
ON target.[JurisdictionCode] = 'QC' AND target.[PosterCode] = source.[PosterCode]
WHEN MATCHED THEN UPDATE SET
    [ObligationCode] = source.[ObligationCode], [AlsoNeedsObligationCode] = source.[AlsoNeedsObligationCode], [SortOrder] = source.[SortOrder],
    [TitleEn] = source.[TitleEn], [TitleFr] = source.[TitleFr], [HintEn] = source.[HintEn], [HintFr] = source.[HintFr],
    [SourceUrlEn] = source.[SourceUrlEn], [SourceUrlFr] = source.[SourceUrlFr]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([JurisdictionCode], [PosterCode], [ObligationCode], [AlsoNeedsObligationCode], [SortOrder], [TitleEn], [TitleFr], [HintEn], [HintFr], [SourceUrlEn], [SourceUrlFr])
    VALUES ('QC', source.[PosterCode], source.[ObligationCode], source.[AlsoNeedsObligationCode], source.[SortOrder], source.[TitleEn], source.[TitleFr],
            source.[HintEn], source.[HintFr], source.[SourceUrlEn], source.[SourceUrlFr])
WHEN NOT MATCHED BY SOURCE AND target.[JurisdictionCode] = 'QC' THEN DELETE;
