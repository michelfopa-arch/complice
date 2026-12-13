-- Québec trainings that prove an obligation (rules.TrainingCourse, roadmap #30). Checked against
-- cnesst.gouv.qc.ca in December 2026. Information, not legal advice. Safe to run again.
MERGE [rules].[TrainingCourse] AS target
USING (VALUES
    ('first_aid', 'first_aid', 10, N'Workplace first aid certificate', N'Certificat de secourisme en milieu de travail',
        N'For the first aiders needed at all times during working hours. The course is given by a training organization recognized by the CNESST, first aiders are paid while in training, and the certificate is renewed every 3 years.',
        N'Pour les secouristes requis en tout temps durant les heures de travail. La formation est donnée par un organisme reconnu par la CNESST, les secouristes sont payés pendant la formation et le certificat se renouvelle tous les 3 ans.',
        36, 0)
) AS source ([TrainingCode], [ObligationCode], [SortOrder], [TitleEn], [TitleFr], [HintEn], [HintFr], [ValidMonths], [EveryEmployee])
ON target.[JurisdictionCode] = 'QC' AND target.[TrainingCode] = source.[TrainingCode]
WHEN MATCHED THEN UPDATE SET
    [ObligationCode] = source.[ObligationCode], [SortOrder] = source.[SortOrder], [TitleEn] = source.[TitleEn], [TitleFr] = source.[TitleFr],
    [HintEn] = source.[HintEn], [HintFr] = source.[HintFr], [ValidMonths] = source.[ValidMonths], [EveryEmployee] = source.[EveryEmployee]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([JurisdictionCode], [TrainingCode], [ObligationCode], [SortOrder], [TitleEn], [TitleFr], [HintEn], [HintFr], [ValidMonths], [EveryEmployee])
    VALUES ('QC', source.[TrainingCode], source.[ObligationCode], source.[SortOrder], source.[TitleEn], source.[TitleFr],
            source.[HintEn], source.[HintFr], source.[ValidMonths], source.[EveryEmployee]);
