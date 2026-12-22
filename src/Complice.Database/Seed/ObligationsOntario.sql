-- Ontario workplace obligations, their conditions and official sources (AD-6).
-- Checked against ontario.ca, e-Laws and wsib.ca in December 2026. Information, not legal advice.
-- No GO statements: this file is included by :r. Safe to run again.
--
-- A law change: give the current row an EffectiveTo, add a row with the same code and a new EffectiveFrom.
-- Never change the meaning of a row that businesses may have relied on.
--
-- Policy and program are two lines (legal review 2026-12-19, A1; OHSA 25(2)(j), 32.0.1 to 32.0.3, 32.0.6, 32.0.7(1)(c)):
-- adopting a policy in Complice marks only the policy. The programs have no template: the owner marks them done.
-- Only the harassment program has a yearly review in the Act; the violence risks are reassessed "as often as is necessary".
-- Done in place, without a new version, before the first customers: an earlier record stays on the policy line.
-- Same on 2026-12-20: the electronic option for posting the policies (OHSA 25(2)(k), 32.0.1(2), since 2024-10-28) adds a
-- way to comply and takes nothing away.

DECLARE @Obligation TABLE
(
    [Code] VARCHAR(60), [Category] VARCHAR(20), [SortOrder] INT,
    [EffectiveFrom] DATE, [EffectiveTo] DATE, [ReviewMonths] INT,
    [TitleEn] NVARCHAR(200), [TitleFr] NVARCHAR(200), [SummaryEn] NVARCHAR(1000), [SummaryFr] NVARCHAR(1000),
    [DueOn] DATE NULL,
    PRIMARY KEY ([Code], [EffectiveFrom])
);
INSERT INTO @Obligation ([Code], [Category], [SortOrder], [EffectiveFrom], [EffectiveTo], [ReviewMonths], [TitleEn], [TitleFr], [SummaryEn], [SummaryFr]) VALUES
('ohs_policy', 'policy', 10, '2000-01-01', NULL, 12,
    N'Written health and safety policy',
    N'Politique écrite de santé et de sécurité au travail',
    N'The Act requires an employer with more than 5 workers regularly employed to write a health and safety policy, post it in the workplace (or make it available electronically, in a format workers can easily open at work, once they have been told where and how) and review it at least once a year.',
    N'La loi exige que l''employeur qui emploie régulièrement plus de 5 travailleuses et travailleurs rédige une politique de santé et de sécurité, l''affiche au travail (ou la rende accessible en format électronique, facile à ouvrir au travail, après avoir indiqué au personnel où et comment la consulter) et la révise au moins une fois par année.'),
('ohs_program', 'safety', 12, '2000-01-01', NULL, NULL,
    N'Health and safety program',
    N'Programme de santé et de sécurité au travail',
    N'The Act requires an employer with more than 5 workers regularly employed to develop and maintain a program to carry out its health and safety policy.',
    N'La loi exige que l''employeur qui emploie régulièrement plus de 5 travailleuses et travailleurs élabore et maintienne un programme pour appliquer sa politique de santé et de sécurité au travail.'),
('violence_policy', 'policy', 20, '2010-06-15', NULL, 12,
    N'Workplace violence policy',
    N'Politique sur la violence au travail',
    N'The Act requires an employer to have a workplace violence policy and to review it at least once a year. With more than 5 workers, the policy must be written and posted (or made available electronically, in a format workers can easily open at work, once they have been told where and how).',
    N'La loi exige que l''employeur ait une politique sur la violence au travail et la révise au moins une fois par année. Avec plus de 5 travailleuses et travailleurs, la politique doit être écrite et affichée (ou rendue accessible en format électronique, facile à ouvrir au travail, après avoir indiqué au personnel où et comment la consulter).'),
('violence_program', 'safety', 22, '2010-06-15', NULL, NULL,
    N'Workplace violence risk assessment and program',
    N'Évaluation des risques et programme sur la violence au travail',
    N'The Act requires an employer to assess the risks of workplace violence, and to develop and maintain a program to carry out its violence policy: how the risks found are controlled, how to get help right away, how workers report incidents, and how the employer investigates and deals with them. The risks are assessed again as often as necessary, and the results are shared with the committee or representative or, if there is neither, with the workers.',
    N'La loi exige que l''employeur évalue les risques de violence au travail, puis élabore et maintienne un programme pour appliquer sa politique sur la violence : comment les risques relevés sont contrôlés, comment obtenir une aide immédiate, comment le personnel signale les incidents et comment l''employeur enquête sur ceux-ci et y fait face. Les risques sont réévalués aussi souvent que nécessaire, et les résultats sont communiqués au comité ou à la personne déléguée ou, à défaut, au personnel.'),
('harassment_policy', 'policy', 30, '2010-06-15', NULL, 12,
    N'Workplace harassment policy',
    N'Politique sur le harcèlement au travail',
    N'The Act requires an employer to have a workplace harassment policy and to review it at least once a year. With more than 5 workers, the policy must be written and posted (or made available electronically, in a format workers can easily open at work, once they have been told where and how).',
    N'La loi exige que l''employeur ait une politique sur le harcèlement au travail et la révise au moins une fois par année. Avec plus de 5 travailleuses et travailleurs, la politique doit être écrite et affichée (ou rendue accessible en format électronique, facile à ouvrir au travail, après avoir indiqué au personnel où et comment la consulter).'),
('harassment_program', 'safety', 32, '2010-06-15', NULL, 12,
    N'Written workplace harassment program',
    N'Programme écrit sur le harcèlement au travail',
    N'The Act requires an employer to develop and maintain a written program to carry out its harassment policy, in consultation with the committee or the health and safety representative, if any: how workers report harassment, including when the employer or supervisor is the alleged harasser, how complaints are investigated and dealt with, how information stays confidential and how the people involved are told the results. The program is reviewed at least once a year.',
    N'La loi exige que l''employeur élabore et maintienne un programme écrit pour appliquer sa politique sur le harcèlement, en consultation avec le comité ou la personne déléguée à la santé et à la sécurité, s''il y en a : comment le personnel signale le harcèlement, y compris quand l''employeur ou la personne qui supervise est en cause, comment les plaintes font l''objet d''une enquête et sont traitées, comment les renseignements restent confidentiels et comment les personnes concernées sont informées des résultats. Le programme est révisé au moins une fois par année.'),
('ohs_poster', 'posting', 40, '2000-01-01', NULL, NULL,
    N'Health and safety poster',
    N'Affiche sur la santé et la sécurité',
    N'The Act requires the employer to post the ministry''s "Health & Safety at Work: Prevention Starts Here" poster and a copy of the Occupational Health and Safety Act where workers can see them, or in a readily accessible electronic format.',
    N'La loi exige que l''employeur place l''affiche officielle du ministère sur la santé et la sécurité au travail et un exemplaire de la Loi sur la santé et la sécurité au travail à un endroit bien en vue, ou sous une forme électronique facilement accessible.'),
('awareness_training', 'training', 50, '2014-07-01', NULL, NULL,
    N'Health and safety awareness training',
    N'Formation de sensibilisation à la santé et à la sécurité',
    N'The regulation requires every worker and supervisor to complete basic health and safety awareness training. Supervisors complete it within one week of starting to supervise. The employer keeps a record of who completed it and when.',
    N'Le règlement exige que chaque travailleuse ou travailleur et chaque personne qui supervise suive la formation de base de sensibilisation à la santé et à la sécurité. Les personnes qui supervisent la suivent dans la semaine où elles commencent à superviser. L''employeur conserve un registre indiquant qui l''a suivie et à quelle date.'),
('hs_representative', 'committee', 60, '2000-01-01', NULL, NULL,
    N'Health and safety representative',
    N'Déléguée ou délégué à la santé et à la sécurité',
    N'With 6 to 19 workers regularly employed, the workers choose one health and safety representative from among themselves.',
    N'Lorsque l''employeur emploie régulièrement de 6 à 19 travailleuses et travailleurs, le personnel choisit en son sein une déléguée ou un délégué à la santé et à la sécurité.'),
('jhsc', 'committee', 70, '2000-01-01', NULL, NULL,
    N'Joint health and safety committee',
    N'Comité mixte sur la santé et la sécurité',
    N'The Act requires a joint health and safety committee where 20 or more workers are regularly employed: at least 2 members under 50 workers and at least 4 from 50 workers, at least half of them workers who do not manage. The members'' names and where they work are posted.',
    N'La loi exige un comité mixte sur la santé et la sécurité lorsque l''employeur emploie régulièrement 20 travailleuses et travailleurs ou plus : au moins 2 membres pour moins de 50 travailleuses et travailleurs et au moins 4 à partir de 50, dont au moins la moitié sont des personnes qui n''exercent pas de fonctions de direction. Le nom des membres et leur lieu de travail sont affichés.'),
('first_aid', 'safety', 80, '2000-01-01', NULL, NULL,
    N'First aid kit, first aiders and "In Case of Injury" poster',
    N'Trousse de premiers soins, secouristes et affiche « En cas de lésion au travail »',
    N'The regulation requires a business covered by WSIB to keep a first aid kit and trained first aiders (the certificate they need depends on the workers per shift), and to post WSIB''s "In Case of Injury at Work" poster (Form 82). First aid certificates are valid for 3 years.',
    N'Le règlement exige qu''une entreprise couverte par la CSPAAT (WSIB) ait une trousse de premiers soins et des secouristes formés (le certificat exigé dépend du personnel présent par quart) et place l''affiche « En cas de lésion au travail » de la CSPAAT (formulaire 82) à la vue du personnel. Les certificats de secourisme sont valides 3 ans.'),
('wsib_registration', 'registration', 90, '2000-01-01', NULL, NULL,
    N'WSIB registration',
    N'Inscription à la CSPAAT (WSIB)',
    N'In most industries, an employer must register with WSIB within 10 days of hiring its first worker. In construction, owners need coverage even without employees. WSIB decides from the business''s activity.',
    N'Dans la plupart des secteurs, l''employeur doit s''inscrire à la CSPAAT dans les 10 jours suivant sa première embauche. En construction, les personnes propriétaires doivent être couvertes même sans personnel. La CSPAAT décide selon l''activité de l''entreprise.'),
('esa_poster', 'posting', 100, '2000-01-01', NULL, NULL,
    N'Employment standards poster for each employee',
    N'Affiche sur les normes d''emploi pour chaque membre du personnel',
    N'The Act requires the employer to give each employee a copy of the latest "Employment Standards in Ontario" poster within 30 days of hiring them.',
    N'La loi exige que l''employeur remette à chaque membre du personnel un exemplaire de la plus récente affiche sur les normes d''emploi en Ontario dans les 30 jours suivant son embauche.'),
('pay_equity', 'pay', 110, '2000-01-01', NULL, NULL,
    N'Pay equity',
    N'Équité salariale',
    N'The Act requires an employer with 10 or more employees in Ontario to make sure female job classes are paid at least as much as male job classes of equal or comparable value, and to keep it that way.',
    N'La loi exige que l''employeur ayant 10 personnes employées ou plus en Ontario s''assure que les catégories d''emplois à prédominance féminine sont payées au moins autant que les catégories à prédominance masculine de valeur égale ou comparable, et qu''il maintienne cet équilibre.'),
('aoda_customer_service', 'accessibility', 120, '2012-01-01', NULL, NULL,
    N'Accessible customer service',
    N'Service à la clientèle accessible',
    N'The accessibility rules require a business to have policies for serving customers with disabilities, train its staff on them and give customers a way to send feedback.',
    N'Les règles d''accessibilité exigent qu''une entreprise ait des politiques pour servir les personnes handicapées, forme son personnel à ces politiques et offre à la clientèle un moyen de transmettre ses commentaires.'),
('aoda_report', 'accessibility', 130, '2012-01-01', '2027-01-01', 36,
    N'Accessibility compliance report',
    N'Rapport de conformité en matière d''accessibilité',
    N'The accessibility rules require an organization with 20 or more employees to file an accessibility compliance report every 3 years. The next deadline is December 31, 2026.',
    N'Les règles d''accessibilité exigent qu''une organisation de 20 personnes employées ou plus dépose un rapport de conformité en matière d''accessibilité tous les 3 ans. La prochaine échéance est le 31 décembre 2026.'),
('aoda_report', 'accessibility', 130, '2027-01-01', NULL, 36,
    N'Accessibility compliance report',
    N'Rapport de conformité en matière d''accessibilité',
    N'The accessibility rules require an organization with 20 or more employees to file an accessibility compliance report every 3 years. The government''s accessibility page gives the next deadline.',
    N'Les règles d''accessibilité exigent qu''une organisation de 20 personnes employées ou plus dépose un rapport de conformité en matière d''accessibilité tous les 3 ans. La page du gouvernement sur l''accessibilité donne la prochaine échéance.'),
('working_at_heights', 'training', 140, '2015-04-01', NULL, NULL,
    N'Working at heights training',
    N'Formation sur le travail en hauteur',
    N'Construction workers who use fall protection need approved working at heights training from an approved provider, valid for 3 years, plus training on the equipment used on site. The employer keeps a record of each worker''s training.',
    N'Les travailleuses et travailleurs de la construction qui utilisent un dispositif de protection contre les chutes doivent suivre une formation approuvée sur le travail en hauteur, donnée par un fournisseur approuvé et valide 3 ans, en plus d''une formation sur l''équipement utilisé sur le chantier. L''employeur conserve un registre de la formation de chaque personne.'),
('disconnect_policy', 'policy', 150, '2022-06-02', NULL, 12,
    N'Written policy on disconnecting from work',
    N'Politique écrite sur la déconnexion du travail',
    N'The Act requires an employer with 25 or more employees on January 1 to have a written policy on disconnecting from work for all employees before March 1 of that year.',
    N'La loi exige que l''employeur ayant 25 personnes employées ou plus le 1er janvier ait, avant le 1er mars de cette année, une politique écrite sur la déconnexion du travail pour tout son personnel.'),
('monitoring_policy', 'policy', 160, '2022-10-11', NULL, 12,
    N'Written policy on electronic monitoring',
    N'Politique écrite sur la surveillance électronique',
    N'The Act requires an employer with 25 or more employees on January 1 to have a written policy before March 1 that says whether and how it monitors employees electronically, and for what purposes.',
    N'La loi exige que l''employeur ayant 25 personnes employées ou plus le 1er janvier ait, avant le 1er mars, une politique écrite qui indique si et comment il surveille électroniquement son personnel, et à quelles fins.'),
('new_hire_info', 'hiring', 170, '2025-07-01', NULL, NULL,
    N'Written job information for new employees',
    N'Renseignements écrits pour les personnes nouvellement embauchées',
    N'The Act requires an employer with 25 or more employees on a new hire''s first day to give them in writing, before that day: the employer''s legal and operating names, contact details, where they will work, starting pay, pay period and pay day, and expected hours.',
    N'La loi exige que l''employeur ayant 25 personnes employées ou plus le premier jour d''une nouvelle personne lui remette par écrit, avant ce jour : le nom légal et le nom commercial de l''entreprise, ses coordonnées, le lieu de travail, le salaire de départ, la période et le jour de paie, et les heures prévues.'),
('job_postings', 'hiring', 180, '2026-01-01', NULL, NULL,
    N'Job posting rules',
    N'Règles sur les offres d''emploi',
    N'If an employer has 25 or more employees on the day it posts a public job ad, the ad must give the expected pay or a pay range of $50,000 or less (not required above $200,000), say whether the job is an existing vacancy and not require Canadian experience. Applicants it interviewed must hear back within 45 days of their last interview.',
    N'Si l''employeur a 25 personnes employées ou plus le jour où il publie une offre d''emploi, l''offre doit indiquer le salaire prévu ou une fourchette d''au plus 50 000 $ (non requis au-delà de 200 000 $), préciser s''il s''agit d''un poste vacant existant et ne pas exiger d''expérience canadienne. Les personnes reçues en entrevue doivent avoir des nouvelles de l''employeur dans les 45 jours suivant leur dernière entrevue.'),
('ai_disclosure', 'hiring', 190, '2026-01-01', NULL, NULL,
    N'Disclose AI use in job postings',
    N'Mentionner l''utilisation de l''IA dans les offres d''emploi',
    N'The Act requires an employer that uses artificial intelligence to screen, assess or select applicants to say so in each public job posting.',
    N'La loi exige que l''employeur qui utilise l''intelligence artificielle pour trier, évaluer ou choisir des personnes candidates l''indique dans chaque offre d''emploi publique.');

-- Known deadlines (rules.Obligation.DueOn). The version from 2027 has none: the next date is not announced yet.
UPDATE @Obligation SET [DueOn] = '2026-12-31' WHERE [Code] = 'aoda_report' AND [EffectiveFrom] = '2012-01-01';

MERGE [rules].[Obligation] AS [target]
USING @Obligation AS [source]
ON [target].[JurisdictionCode] = 'ON' AND [target].[ObligationCode] = [source].[Code] AND [target].[EffectiveFrom] = [source].[EffectiveFrom]
WHEN MATCHED THEN
    UPDATE SET [Category] = [source].[Category], [SortOrder] = [source].[SortOrder], [EffectiveTo] = [source].[EffectiveTo],
               [ReviewMonths] = [source].[ReviewMonths], [DueOn] = [source].[DueOn], [TitleEn] = [source].[TitleEn], [TitleFr] = [source].[TitleFr],
               [SummaryEn] = [source].[SummaryEn], [SummaryFr] = [source].[SummaryFr]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([JurisdictionCode], [ObligationCode], [Category], [SortOrder], [EffectiveFrom], [EffectiveTo], [ReviewMonths], [DueOn],
            [TitleEn], [TitleFr], [SummaryEn], [SummaryFr])
    VALUES ('ON', [source].[Code], [source].[Category], [source].[SortOrder], [source].[EffectiveFrom], [source].[EffectiveTo],
            [source].[ReviewMonths], [source].[DueOn], [source].[TitleEn], [source].[TitleFr], [source].[SummaryEn], [source].[SummaryFr]);

-- Conditions, for every version of each code. Headcount thresholds use the bands below.
DECLARE @Band TABLE ([Band] VARCHAR(10), [OptionCode] VARCHAR(40));
INSERT INTO @Band VALUES
    ('6+', 'n6_9'), ('6+', 'n10_19'), ('6+', 'n20_24'), ('6+', 'n25_49'), ('6+', 'n50_99'), ('6+', 'n100_plus'),
    ('6-19', 'n6_9'), ('6-19', 'n10_19'),
    ('10+', 'n10_19'), ('10+', 'n20_24'), ('10+', 'n25_49'), ('10+', 'n50_99'), ('10+', 'n100_plus'),
    ('20+', 'n20_24'), ('20+', 'n25_49'), ('20+', 'n50_99'), ('20+', 'n100_plus'),
    ('25+', 'n25_49'), ('25+', 'n50_99'), ('25+', 'n100_plus');

DECLARE @Condition TABLE ([Code] VARCHAR(60), [QuestionCode] VARCHAR(40), [OptionCode] VARCHAR(40));
INSERT INTO @Condition ([Code], [QuestionCode], [OptionCode])
SELECT r.[Code], 'headcount', b.[OptionCode]
FROM (VALUES ('ohs_policy', '6+'), ('ohs_program', '6+'), ('hs_representative', '6-19'), ('jhsc', '20+'), ('pay_equity', '10+'),
             ('aoda_report', '20+'), ('disconnect_policy', '25+'), ('monitoring_policy', '25+'),
             ('new_hire_info', '25+'), ('job_postings', '25+'), ('ai_disclosure', '25+')) AS r ([Code], [Band])
JOIN @Band b ON b.[Band] = r.[Band];
INSERT INTO @Condition VALUES
    ('working_at_heights', 'sector', 'construction'),
    ('ai_disclosure', 'ai_hiring', 'yes');

DELETE c FROM [rules].[ObligationCondition] c
JOIN [rules].[Obligation] o ON o.[ObligationId] = c.[ObligationId]
WHERE o.[JurisdictionCode] = 'ON';

INSERT INTO [rules].[ObligationCondition] ([ObligationId], [JurisdictionCode], [QuestionCode], [OptionCode])
SELECT o.[ObligationId], 'ON', c.[QuestionCode], c.[OptionCode]
FROM @Condition c
JOIN [rules].[Obligation] o ON o.[JurisdictionCode] = 'ON' AND o.[ObligationCode] = c.[Code];

-- Sources, for every version of each code.
DECLARE @Source TABLE ([Code] VARCHAR(60), [SortOrder] INT, [TitleEn] NVARCHAR(300), [TitleFr] NVARCHAR(300), [UrlEn] NVARCHAR(500), [UrlFr] NVARCHAR(500));
DECLARE @Ohsa NVARCHAR(500) = N'https://www.ontario.ca/laws/statute/90o01', @OhsaFr NVARCHAR(500) = N'https://www.ontario.ca/fr/lois/loi/90o01';
DECLARE @Esa NVARCHAR(500) = N'https://www.ontario.ca/laws/statute/00e41', @EsaFr NVARCHAR(500) = N'https://www.ontario.ca/fr/lois/loi/00e41';
DECLARE @Reg297 NVARCHAR(500) = N'https://www.ontario.ca/laws/regulation/130297', @Reg297Fr NVARCHAR(500) = N'https://www.ontario.ca/fr/lois/reglement/130297';
DECLARE @EsaGuide NVARCHAR(500) = N'https://www.ontario.ca/document/your-guide-employment-standards-act-0/';
DECLARE @Committees NVARCHAR(500) = N'https://www.ontario.ca/page/guide-health-and-safety-committees-and-representatives';
DECLARE @Aoda NVARCHAR(500) = N'https://www.ontario.ca/page/accessibility-rules-businesses-and-non-profits';
INSERT INTO @Source VALUES
    ('ohs_policy', 1, N'Occupational Health and Safety Act, clause 25(2)(j)', N'Loi sur la santé et la sécurité au travail, alinéa 25(2)j)', @Ohsa, @OhsaFr),
    ('ohs_policy', 2, N'Ontario: Posters required in the workplace', N'Ontario : affiches obligatoires au travail', N'https://www.ontario.ca/page/posters-required-workplace', NULL),
    ('ohs_program', 1, N'Occupational Health and Safety Act, clause 25(2)(j)', N'Loi sur la santé et la sécurité au travail, alinéa 25(2)j)', @Ohsa, @OhsaFr),
    ('violence_policy', 1, N'Occupational Health and Safety Act, sections 32.0.1 to 32.0.5', N'Loi sur la santé et la sécurité au travail, articles 32.0.1 à 32.0.5', @Ohsa, @OhsaFr),
    ('violence_policy', 2, N'Ontario: Understand the law on workplace violence and harassment', N'Ontario : comprendre la loi sur la violence et le harcèlement au travail', N'https://www.ontario.ca/page/understand-law-workplace-violence-and-harassment', NULL),
    ('violence_program', 1, N'Occupational Health and Safety Act, sections 32.0.1 to 32.0.5', N'Loi sur la santé et la sécurité au travail, articles 32.0.1 à 32.0.5', @Ohsa, @OhsaFr),
    ('violence_program', 2, N'Ontario: Understand the law on workplace violence and harassment', N'Ontario : comprendre la loi sur la violence et le harcèlement au travail', N'https://www.ontario.ca/page/understand-law-workplace-violence-and-harassment', NULL),
    ('harassment_policy', 1, N'Occupational Health and Safety Act, sections 32.0.1, 32.0.6 and 32.0.7', N'Loi sur la santé et la sécurité au travail, articles 32.0.1, 32.0.6 et 32.0.7', @Ohsa, @OhsaFr),
    ('harassment_policy', 2, N'Ontario: Code of practice to address workplace harassment', N'Ontario : code de pratique sur le harcèlement au travail', N'https://www.ontario.ca/page/code-practice-address-workplace-harassment', NULL),
    ('harassment_program', 1, N'Occupational Health and Safety Act, sections 32.0.1, 32.0.6 and 32.0.7', N'Loi sur la santé et la sécurité au travail, articles 32.0.1, 32.0.6 et 32.0.7', @Ohsa, @OhsaFr),
    ('harassment_program', 2, N'Ontario: Code of practice to address workplace harassment', N'Ontario : code de pratique sur le harcèlement au travail', N'https://www.ontario.ca/page/code-practice-address-workplace-harassment', NULL),
    ('ohs_poster', 1, N'Ontario: Posters required in the workplace', N'Ontario : affiches obligatoires au travail', N'https://www.ontario.ca/page/posters-required-workplace', NULL),
    ('awareness_training', 1, N'O. Reg. 297/13: Occupational Health and Safety Awareness and Training', N'Règl. de l''Ont. 297/13 : sensibilisation et formation en matière de santé et de sécurité au travail', @Reg297, @Reg297Fr),
    ('awareness_training', 2, N'Ontario: Guide to basic awareness training requirements', N'Ontario : guide sur la formation de base de sensibilisation', N'https://www.ontario.ca/document/guide-occupational-health-and-safety-act-requirements-basic-awareness-training', NULL),
    ('hs_representative', 1, N'Occupational Health and Safety Act, section 8', N'Loi sur la santé et la sécurité au travail, article 8', @Ohsa, @OhsaFr),
    ('hs_representative', 2, N'Ontario: Guide for health and safety committees and representatives', N'Ontario : guide sur les comités et délégués à la santé et à la sécurité', @Committees, NULL),
    ('jhsc', 1, N'Occupational Health and Safety Act, section 9', N'Loi sur la santé et la sécurité au travail, article 9', @Ohsa, @OhsaFr),
    ('jhsc', 2, N'Ontario: Guide for health and safety committees and representatives', N'Ontario : guide sur les comités et délégués à la santé et à la sécurité', @Committees, NULL),
    ('first_aid', 1, N'R.R.O. 1990, Reg. 1101: First Aid Requirements', N'R.R.O. 1990, Règl. 1101 : exigences en matière de premiers soins', N'https://www.ontario.ca/laws/regulation/901101', N'https://www.ontario.ca/fr/lois/reglement/901101'),
    ('first_aid', 2, N'WSIB: First aid program', N'CSPAAT : programme de premiers soins', N'https://www.wsib.ca/en/firstaid', NULL),
    ('wsib_registration', 1, N'WSIB: Registration questions and answers', N'CSPAAT : questions et réponses sur l''inscription', N'https://www.wsib.ca/en/businesses/registration-and-coverage/questions-and-answers-registration', NULL),
    ('esa_poster', 1, N'Your guide to the Employment Standards Act: Mandatory poster and information sheets', N'Guide de la Loi sur les normes d''emploi : affiche et fiches d''information obligatoires', @EsaGuide + N'mandatory-poster-and-information-sheets', NULL),
    ('pay_equity', 1, N'Pay Equity Act', N'Loi sur l''équité salariale', N'https://www.ontario.ca/laws/statute/90p07', N'https://www.ontario.ca/fr/lois/loi/90p07'),
    ('pay_equity', 2, N'Pay Equity Office: I hire in Ontario', N'Bureau de l''équité salariale : j''embauche en Ontario', N'https://payequity.gov.on.ca/i-hire-in-ontario/', NULL),
    ('aoda_customer_service', 1, N'Ontario: Accessibility rules for businesses and non-profits', N'Ontario : règles d''accessibilité pour les entreprises et les organismes sans but lucratif', @Aoda, NULL),
    ('aoda_report', 1, N'Ontario: Accessibility rules for businesses and non-profits', N'Ontario : règles d''accessibilité pour les entreprises et les organismes sans but lucratif', @Aoda, NULL),
    ('working_at_heights', 1, N'O. Reg. 297/13, sections 6 to 10', N'Règl. de l''Ont. 297/13, articles 6 à 10', @Reg297, @Reg297Fr),
    ('disconnect_policy', 1, N'Employment Standards Act, section 21.1.2', N'Loi sur les normes d''emploi, article 21.1.2', @Esa, @EsaFr),
    ('disconnect_policy', 2, N'Your guide to the Employment Standards Act: Written policy on disconnecting from work', N'Guide de la Loi sur les normes d''emploi : politique écrite sur la déconnexion du travail', @EsaGuide + N'written-policy-disconnecting-from-work', NULL),
    ('monitoring_policy', 1, N'Employment Standards Act, section 41.1.1', N'Loi sur les normes d''emploi, article 41.1.1', @Esa, @EsaFr),
    ('monitoring_policy', 2, N'Your guide to the Employment Standards Act: Written policy on electronic monitoring', N'Guide de la Loi sur les normes d''emploi : politique écrite sur la surveillance électronique', @EsaGuide + N'written-policy-electronic-monitoring-employees', NULL),
    ('new_hire_info', 1, N'Your guide to the Employment Standards Act: Mandatory information for employees', N'Guide de la Loi sur les normes d''emploi : renseignements obligatoires pour les employés', @EsaGuide + N'mandatory-information-employees', NULL),
    ('job_postings', 1, N'Your guide to the Employment Standards Act: Publicly advertised job postings', N'Guide de la Loi sur les normes d''emploi : offres d''emploi annoncées publiquement', @EsaGuide + N'requirements-related-publicly-advertised-job', NULL),
    ('job_postings', 2, N'O. Reg. 476/24: Rules and exemptions re job postings', N'Règl. de l''Ont. 476/24 : règles et exemptions concernant les offres d''emploi', N'https://www.ontario.ca/laws/regulation/r24476', N'https://www.ontario.ca/fr/lois/reglement/r24476'),
    ('ai_disclosure', 1, N'Your guide to the Employment Standards Act: Publicly advertised job postings', N'Guide de la Loi sur les normes d''emploi : offres d''emploi annoncées publiquement', @EsaGuide + N'requirements-related-publicly-advertised-job', NULL);

DELETE s FROM [rules].[ObligationSource] s
JOIN [rules].[Obligation] o ON o.[ObligationId] = s.[ObligationId]
WHERE o.[JurisdictionCode] = 'ON';

INSERT INTO [rules].[ObligationSource] ([ObligationId], [SortOrder], [TitleEn], [TitleFr], [UrlEn], [UrlFr])
SELECT o.[ObligationId], s.[SortOrder], s.[TitleEn], s.[TitleFr], s.[UrlEn], s.[UrlFr]
FROM @Source s
JOIN [rules].[Obligation] o ON o.[JurisdictionCode] = 'ON' AND o.[ObligationCode] = s.[Code];
