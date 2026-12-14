-- Ontario trainings that prove an obligation (rules.TrainingCourse). Safe to run again.
MERGE [rules].[TrainingCourse] AS target
USING (VALUES
    ('awareness_worker', 'awareness_training', 10, N'Worker health and safety awareness', N'Sensibilisation du personnel à la santé et à la sécurité',
        N'Every worker completes it as soon as possible after starting. Ontario''s free online course "Worker Health and Safety Awareness in 4 Steps" gives a certificate.',
        N'Chaque travailleuse ou travailleur la suit dès que possible après son entrée en fonction. Le cours en ligne gratuit de l''Ontario « Sensibilisation des travailleurs à la santé et à la sécurité en 4 étapes » donne un certificat.',
        NULL, 1),
    ('awareness_supervisor', 'awareness_training', 20, N'Supervisor health and safety awareness', N'Sensibilisation des personnes qui supervisent à la santé et à la sécurité',
        N'Each supervisor completes it within one week of starting to supervise. Ontario offers a free online course with a certificate.',
        N'Chaque personne qui supervise la suit dans la semaine suivant le début de ses fonctions de supervision. L''Ontario offre un cours en ligne gratuit avec certificat.',
        NULL, 0),
    ('first_aid', 'first_aid', 30, N'First aid certificate', N'Certificat de secourisme',
        N'For the first aiders on each shift. Use a provider approved by WSIB. Certificates are valid for 3 years.',
        N'Pour les secouristes de chaque quart. Choisissez un fournisseur approuvé par la CSPAAT. Les certificats sont valides 3 ans.',
        36, 0),
    ('working_at_heights', 'working_at_heights', 40, N'Working at heights', N'Travail en hauteur',
        N'For construction workers who use fall protection. The course must be approved by Ontario''s Chief Prevention Officer and is valid for 3 years.',
        N'Pour les travailleuses et travailleurs de la construction qui utilisent un dispositif de protection contre les chutes. Le cours doit être approuvé par le directeur général de la prévention de l''Ontario et est valide 3 ans.',
        36, 0)
) AS source ([TrainingCode], [ObligationCode], [SortOrder], [TitleEn], [TitleFr], [HintEn], [HintFr], [ValidMonths], [EveryEmployee])
ON target.[JurisdictionCode] = 'ON' AND target.[TrainingCode] = source.[TrainingCode]
WHEN MATCHED THEN UPDATE SET
    [ObligationCode] = source.[ObligationCode], [SortOrder] = source.[SortOrder], [TitleEn] = source.[TitleEn], [TitleFr] = source.[TitleFr],
    [HintEn] = source.[HintEn], [HintFr] = source.[HintFr], [ValidMonths] = source.[ValidMonths], [EveryEmployee] = source.[EveryEmployee]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([JurisdictionCode], [TrainingCode], [ObligationCode], [SortOrder], [TitleEn], [TitleFr], [HintEn], [HintFr], [ValidMonths], [EveryEmployee])
    VALUES ('ON', source.[TrainingCode], source.[ObligationCode], source.[SortOrder], source.[TitleEn], source.[TitleFr],
            source.[HintEn], source.[HintFr], source.[ValidMonths], source.[EveryEmployee]);
