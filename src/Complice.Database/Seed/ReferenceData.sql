-- Reference data shared by every environment. No GO statements: this file is included by :r.
MERGE [rules].[Jurisdiction] AS [target]
USING (VALUES
    ('ON', N'Ontario', N'Ontario', 1),
    ('QC', N'Quebec',  N'Québec',  1)   -- Open since roadmap #28.
) AS [source] ([JurisdictionCode], [NameEn], [NameFr], [IsActive])
ON [target].[JurisdictionCode] = [source].[JurisdictionCode]
WHEN MATCHED THEN
    UPDATE SET [NameEn] = [source].[NameEn], [NameFr] = [source].[NameFr], [IsActive] = [source].[IsActive]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([JurisdictionCode], [NameEn], [NameFr], [IsActive])
    VALUES ([source].[JurisdictionCode], [source].[NameEn], [source].[NameFr], [source].[IsActive]);

-- Setup questions for Ontario (AD-16: the first one checks that all employees work in the province).
-- Codes are stable: the rules engine and saved answers refer to them. Change texts freely.
MERGE [rules].[ProfileQuestion] AS [target]
USING (VALUES
    ('ON', 'all_in_province', 10,
        N'Do all your employees work in Ontario?',
        N'Toutes les personnes que vous employez travaillent-elles en Ontario?',
        NULL, NULL,
        N'Complice covers businesses whose employees all work in one province. Employees in other provinces follow different rules.',
        N'Complice s''adresse aux entreprises dont tout le personnel travaille dans une seule province. Le personnel des autres provinces suit d''autres règles.'),
    ('ON', 'headcount', 20,
        N'How many people work for your business in Ontario?',
        N'Combien de personnes travaillent pour votre entreprise en Ontario?',
        N'Count full-time, part-time and seasonal staff. Near a threshold, check the rule''s source.',
        N'Comptez le personnel à temps plein, à temps partiel et saisonnier. Près d''un seuil, vérifiez la source de la règle.',
        N'Several Ontario obligations start at a given number of employees. We show what may apply to businesses like yours.',
        N'Plusieurs obligations en Ontario commencent à partir d''une certaine taille de personnel. Nous affichons ce qui peut s''appliquer aux entreprises comme la vôtre.'),
    ('ON', 'sector', 30,
        N'What does your business mainly do?',
        N'Quelle est l''activité principale de votre entreprise?',
        NULL, NULL,
        N'Some sectors, such as construction, have their own health and safety rules. Complice lists only a few of them, such as working at heights training in construction: check the rules of your sector with the Ministry of Labour.',
        N'Certains secteurs, comme la construction, ont leurs propres règles de santé et de sécurité. Complice n''en présente que quelques-unes, comme la formation sur le travail en hauteur en construction : vérifiez les règles de votre secteur auprès du ministère du Travail.'),
    ('ON', 'unionized', 40,
        N'Are any of your employees unionized?',
        N'Une partie de votre personnel est-elle syndiquée?',
        NULL, NULL,
        N'A collective agreement can add to or change some obligations. Complice does not take collective agreements into account: check yours.',
        N'Une convention collective peut ajouter ou modifier certaines obligations. Complice ne tient pas compte des conventions collectives : vérifiez la vôtre.'),
    ('ON', 'ai_hiring', 50,
        N'Do you use artificial intelligence (AI) to screen, assess or select job applicants?',
        N'Utilisez-vous l''intelligence artificielle (IA) pour trier, évaluer ou choisir des personnes candidates?',
        NULL, NULL,
        N'Ontario job postings may have to say when AI is used in hiring.',
        N'En Ontario, une offre d''emploi peut devoir mentionner l''utilisation de l''IA dans l''embauche.'),
    ('ON', 'vehicles_equipment', 60,
        N'Do your workers drive company vehicles or operate machinery or equipment?',
        N'Votre personnel conduit-il des véhicules de l''entreprise ou utilise-t-il des machines ou de l''équipement?',
        NULL, NULL,
        N'This can require extra training and safety records.',
        N'Cela peut exiger de la formation et des registres de sécurité supplémentaires.'),
    -- Roadmap #77: a "yes" points the quiz to the WSIB clearance guide, and its count measures demand for #76.
    ('ON', 'subcontractors', 70,
        N'Do you hire contractors or subcontractors to do work for your business?',
        N'Faites-vous appel à des entreprises sous-traitantes pour faire des travaux pour votre entreprise?',
        N'For example cleaning, snow removal, renovation, repairs or maintenance.',
        N'Par exemple l''entretien ménager, le déneigement, la rénovation, les réparations ou l''entretien.',
        N'A business that hires a contractor can be held liable for the contractor''s unpaid WSIB premiums. We point you to our free guide on the WSIB clearance.',
        N'Une entreprise qui fait appel à une entreprise sous-traitante peut devoir payer les primes impayées de celle-ci à la CSPAAT. Nous vous dirigeons vers notre guide gratuit sur le certificat de décharge.'),
    -- Québec (roadmap #28). French first: the French text is the reference.
    ('QC', 'all_in_province', 10,
        N'Do all your employees work in Québec?',
        N'Toutes les personnes que vous employez travaillent-elles au Québec?',
        NULL, NULL,
        N'Complice covers businesses whose employees all work in one province. Employees in other provinces follow different rules.',
        N'Complice s''adresse aux entreprises dont tout le personnel travaille dans une seule province. Le personnel des autres provinces suit d''autres règles.'),
    ('QC', 'headcount', 20,
        N'How many people work for your business in Québec?',
        N'Combien de personnes travaillent pour votre entreprise au Québec?',
        N'Count full-time, part-time and seasonal employees. If you have several establishments, count the largest one for health and safety. Each law counts in its own way: near a threshold, check the rule''s official source.',
        N'Comptez le personnel à temps plein, à temps partiel et saisonnier. Si vous avez plusieurs établissements, comptez le plus grand pour la santé et la sécurité. Chaque loi compte à sa façon : près d''un seuil, vérifiez la source officielle de la règle.',
        N'Several Québec obligations start at a given number of employees: 10 for pay equity, 20 for the prevention program, 25 for francization.',
        N'Plusieurs obligations au Québec commencent à partir d''un certain nombre de personnes : 10 pour l''équité salariale, 20 pour le programme de prévention, 25 pour la francisation.'),
    ('QC', 'sector', 30,
        N'What does your business mainly do?',
        N'Quelle est l''activité principale de votre entreprise?',
        NULL, NULL,
        N'Some sectors, such as construction, have their own health and safety rules. Complice does not list them yet: check the rules of your sector with the CNESST.',
        N'Certains secteurs, comme la construction, ont leurs propres règles de santé et de sécurité. Complice ne les présente pas encore : vérifiez les règles de votre secteur auprès de la CNESST.'),
    ('QC', 'unionized', 40,
        N'Are any of your employees unionized?',
        N'Une partie de votre personnel est-elle syndiquée?',
        NULL, NULL,
        N'A collective agreement can add to or change some obligations. Complice does not take collective agreements into account: check yours.',
        N'Une convention collective peut ajouter ou modifier certaines obligations. Complice ne tient pas compte des conventions collectives : vérifiez la vôtre.'),
    ('QC', 'payroll_2m', 50,
        N'Is your total payroll for the year over $2 million?',
        N'Votre masse salariale de l''année dépasse-t-elle 2 millions de dollars?',
        NULL, NULL,
        N'Above $2 million, Québec asks you to invest at least 1% of payroll in training.',
        N'Au-delà de 2 millions de dollars, le Québec vous demande de consacrer au moins 1 % de la masse salariale à la formation.'),
    ('QC', 'subcontractors', 60,
        N'Do you hire other businesses (subcontractors) to do work for your business?',
        N'Faites-vous appel à d''autres entreprises (sous-traitance) pour faire des travaux pour votre entreprise?',
        N'For example cleaning, snow removal, renovation, repairs or maintenance.',
        N'Par exemple l''entretien ménager, le déneigement, la rénovation, les réparations ou l''entretien.',
        N'A business that hires another employer for a contract can be held liable for its unpaid CNESST premiums. We point you to our free guide on the CNESST attestation de conformité.',
        N'Une entreprise qui retient les services d''un autre employeur pour un contrat peut devoir payer les cotisations que celui-ci doit à la CNESST. Nous vous dirigeons vers notre guide gratuit sur l''attestation de conformité.')
) AS [source] ([JurisdictionCode], [QuestionCode], [SortOrder], [TextEn], [TextFr], [HintEn], [HintFr], [WhyEn], [WhyFr])
ON [target].[JurisdictionCode] = [source].[JurisdictionCode] AND [target].[QuestionCode] = [source].[QuestionCode]
WHEN MATCHED THEN
    UPDATE SET [SortOrder] = [source].[SortOrder], [TextEn] = [source].[TextEn], [TextFr] = [source].[TextFr],
               [HintEn] = [source].[HintEn], [HintFr] = [source].[HintFr], [WhyEn] = [source].[WhyEn], [WhyFr] = [source].[WhyFr],
               [IsActive] = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([JurisdictionCode], [QuestionCode], [SortOrder], [TextEn], [TextFr], [HintEn], [HintFr], [WhyEn], [WhyFr])
    VALUES ([source].[JurisdictionCode], [source].[QuestionCode], [source].[SortOrder], [source].[TextEn], [source].[TextFr],
            [source].[HintEn], [source].[HintFr], [source].[WhyEn], [source].[WhyFr]);

MERGE [rules].[ProfileOption] AS [target]
USING (VALUES
    ('ON', 'all_in_province',    'yes',          10, N'Yes', N'Oui'),
    ('ON', 'all_in_province',    'no',           20, N'No, some work in another province', N'Non, certains travaillent dans une autre province'),
    ('ON', 'headcount',          'n1_5',         10, N'1 to 5',       N'1 à 5'),
    ('ON', 'headcount',          'n6_9',         20, N'6 to 9',       N'6 à 9'),
    ('ON', 'headcount',          'n10_19',       25, N'10 to 19',     N'10 à 19'),
    ('ON', 'headcount',          'n20_24',       30, N'20 to 24',     N'20 à 24'),
    ('ON', 'headcount',          'n25_49',       40, N'25 to 49',     N'25 à 49'),
    ('ON', 'headcount',          'n50_99',       50, N'50 to 99',     N'50 à 99'),
    ('ON', 'headcount',          'n100_plus',    60, N'100 or more',  N'100 ou plus'),
    ('ON', 'sector',             'food',         10, N'Restaurant, café or catering', N'Restaurant, café ou traiteur'),
    ('ON', 'sector',             'retail',       20, N'Retail store', N'Commerce de détail'),
    ('ON', 'sector',             'health',       30, N'Health care or clinic', N'Soins de santé ou clinique'),
    ('ON', 'sector',             'construction', 40, N'Construction or renovation', N'Construction ou rénovation'),
    ('ON', 'sector',             'industrial',   50, N'Manufacturing, warehouse or other industrial work', N'Fabrication, entrepôt ou autre travail industriel'),
    ('ON', 'sector',             'office',       60, N'Office or professional services', N'Bureau ou services professionnels'),
    ('ON', 'sector',             'other',        70, N'Other', N'Autre'),
    ('ON', 'unionized',          'yes',          10, N'Yes', N'Oui'),
    ('ON', 'unionized',          'no',           20, N'No',  N'Non'),
    ('ON', 'ai_hiring',          'yes',          10, N'Yes', N'Oui'),
    ('ON', 'ai_hiring',          'no',           20, N'No',  N'Non'),
    ('ON', 'vehicles_equipment', 'yes',          10, N'Yes', N'Oui'),
    ('ON', 'vehicles_equipment', 'no',           20, N'No',  N'Non'),
    ('QC', 'all_in_province',    'yes',          10, N'Yes', N'Oui'),
    ('QC', 'all_in_province',    'no',           20, N'No, some work in another province', N'Non, certaines personnes travaillent dans une autre province'),
    ('QC', 'headcount',          'n1_5',         10, N'1 to 5',       N'1 à 5'),
    ('QC', 'headcount',          'n6_9',         20, N'6 to 9',       N'6 à 9'),
    ('QC', 'headcount',          'n10_19',       25, N'10 to 19',     N'10 à 19'),
    ('QC', 'headcount',          'n20_24',       30, N'20 to 24',     N'20 à 24'),
    ('QC', 'headcount',          'n25_49',       40, N'25 to 49',     N'25 à 49'),
    ('QC', 'headcount',          'n50_99',       50, N'50 to 99',     N'50 à 99'),
    ('QC', 'headcount',          'n100_plus',    60, N'100 or more',  N'100 ou plus'),
    ('QC', 'sector',             'food',         10, N'Restaurant, café or catering', N'Restaurant, café ou traiteur'),
    ('QC', 'sector',             'retail',       20, N'Retail store', N'Commerce de détail'),
    ('QC', 'sector',             'health',       30, N'Health care or clinic', N'Soins de santé ou clinique'),
    ('QC', 'sector',             'construction', 40, N'Construction or renovation', N'Construction ou rénovation'),
    ('QC', 'sector',             'industrial',   50, N'Manufacturing, warehouse or other industrial work', N'Fabrication, entrepôt ou autre travail industriel'),
    ('QC', 'sector',             'office',       60, N'Office or professional services', N'Bureau ou services professionnels'),
    ('QC', 'sector',             'other',        70, N'Other', N'Autre'),
    ('QC', 'unionized',          'yes',          10, N'Yes', N'Oui'),
    ('QC', 'unionized',          'no',           20, N'No',  N'Non'),
    ('QC', 'payroll_2m',         'yes',          10, N'Yes', N'Oui'),
    ('QC', 'payroll_2m',         'no',           20, N'No or not sure', N'Non ou je ne sais pas'),
    ('ON', 'subcontractors',     'yes',          10, N'Yes', N'Oui'),
    ('ON', 'subcontractors',     'no',           20, N'No',  N'Non'),
    ('QC', 'subcontractors',     'yes',          10, N'Yes', N'Oui'),
    ('QC', 'subcontractors',     'no',           20, N'No',  N'Non')
) AS [source] ([JurisdictionCode], [QuestionCode], [OptionCode], [SortOrder], [LabelEn], [LabelFr])
ON [target].[JurisdictionCode] = [source].[JurisdictionCode] AND [target].[QuestionCode] = [source].[QuestionCode]
   AND [target].[OptionCode] = [source].[OptionCode]
WHEN MATCHED THEN
    UPDATE SET [SortOrder] = [source].[SortOrder], [LabelEn] = [source].[LabelEn], [LabelFr] = [source].[LabelFr]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([JurisdictionCode], [QuestionCode], [OptionCode], [SortOrder], [LabelEn], [LabelFr])
    VALUES ([source].[JurisdictionCode], [source].[QuestionCode], [source].[OptionCode], [source].[SortOrder], [source].[LabelEn], [source].[LabelFr]);

-- Retired options. "6 to 19" was split at 10 employees, where the Pay Equity Act starts.
DELETE FROM [rules].[ProfileOption] WHERE [JurisdictionCode] = 'ON' AND [QuestionCode] = 'headcount' AND [OptionCode] = 'n6_19';
