-- Québec workplace obligations, their conditions and official sources (AD-6, roadmap #28).
-- Checked against cnesst.gouv.qc.ca, legisquebec.gouv.qc.ca, quebec.ca and revenuquebec.ca in December 2026.
-- Information, not legal advice. No GO statements: this file is included by :r. Safe to run again.
--
-- A law change: give the current row an EffectiveTo, add a row with the same code and a new EffectiveFrom.
-- Never change the meaning of a row that businesses may have relied on.

DECLARE @QcObligation TABLE
(
    [Code] VARCHAR(60), [Category] VARCHAR(20), [SortOrder] INT,
    [EffectiveFrom] DATE, [EffectiveTo] DATE, [ReviewMonths] INT,
    [TitleEn] NVARCHAR(200), [TitleFr] NVARCHAR(200), [SummaryEn] NVARCHAR(1000), [SummaryFr] NVARCHAR(1000),
    PRIMARY KEY ([Code], [EffectiveFrom])
);
INSERT INTO @QcObligation ([Code], [Category], [SortOrder], [EffectiveFrom], [EffectiveTo], [ReviewMonths], [TitleEn], [TitleFr], [SummaryEn], [SummaryFr]) VALUES
('harassment_policy', 'policy', 10, '2019-01-01', NULL, 12,
    N'Psychological and sexual harassment policy',
    N'Politique de prévention et de prise en charge du harcèlement psychologique',
    N'Every employer must adopt a policy to prevent psychological harassment and deal with complaints, with a part on sexual conduct, and make it available to employees. Since September 2024 it must cover, among other things, how risks are identified and controlled, training, who receives complaints, how to complain, the investigation process, protection of the people involved and confidentiality. Since October 1, 2025 it is part of your prevention program or action plan. From May 27, 2027, a regulation on sexual violence adds written information to all workers, the right of a person who complains or reports to be accompanied by a person of their choosing, and a designated person who acts impartially; from May 27, 2028, training every 3 years.',
    N'Tout employeur doit adopter une politique de prévention et de prise en charge des situations de harcèlement psychologique, avec un volet sur les conduites à caractère sexuel, et la rendre disponible au personnel. Depuis septembre 2024, elle doit notamment prévoir comment les risques sont repérés et contrôlés, la formation, les personnes désignées pour recevoir les plaintes, la façon de porter plainte, le processus d''enquête, la protection des personnes concernées et la confidentialité. Depuis le 1er octobre 2025, elle fait partie du programme de prévention ou du plan d''action. À compter du 27 mai 2027, un règlement sur la violence à caractère sexuel ajoute une information écrite à tout le personnel, le droit de la personne qui porte plainte ou fait un signalement d''être accompagnée par la personne de son choix et une personne désignée qui agit avec impartialité; à compter du 27 mai 2028, une formation tous les 3 ans.'),
('prevention_action_plan', 'safety', 20, '2025-10-01', NULL, 12,
    N'Health and safety action plan',
    N'Plan d''action en santé et en sécurité',
    N'The law requires an establishment with 19 workers or fewer to have a written action plan that identifies the risks in the workplace, including psychosocial risks, and the measures to eliminate or control them, with who does what and by when. The employer has 1 year from the time this obligation applies, unless it already has, or must have, a prevention program: then the plan is required right away.',
    N'La loi exige qu''un établissement de 19 travailleuses et travailleurs ou moins ait un plan d''action écrit qui identifie les risques présents au travail, y compris les risques psychosociaux, et les mesures pour les éliminer ou les contrôler, avec les responsables et les échéances. L''employeur dispose d''un an à compter du moment où cette obligation s''applique, sauf s''il a déjà, ou doit avoir, un programme de prévention : le plan est alors requis sans délai.'),
('hs_liaison_officer', 'committee', 30, '2025-10-01', NULL, NULL,
    N'Health and safety liaison officer',
    N'Agente ou agent de liaison en santé et en sécurité',
    N'In an establishment with 19 workers or fewer, a health and safety liaison officer takes part in identifying risks and helps carry out the action plan.',
    N'Dans un établissement de 19 travailleuses et travailleurs ou moins, une agente ou un agent de liaison en santé et en sécurité participe à l''identification des risques et aide à mettre en œuvre le plan d''action.'),
('prevention_program', 'safety', 40, '2025-10-01', NULL, 12,
    N'Prevention program',
    N'Programme de prévention',
    N'The law requires an establishment with 20 or more workers to have a written prevention program that identifies and analyzes the risks, including psychosocial risks, sets out the measures to eliminate or control them, and covers training, inspections and health monitoring. The program is kept up to date. The employer has 1 year from the time this obligation applies.',
    N'La loi exige qu''un établissement de 20 travailleuses et travailleurs ou plus ait un programme de prévention écrit qui identifie et analyse les risques, y compris les risques psychosociaux, prévoit les mesures pour les éliminer ou les contrôler et couvre la formation, les inspections et la surveillance de la santé. Le programme est tenu à jour. L''employeur dispose d''un an à compter du moment où cette obligation s''applique.'),
('hs_committee', 'committee', 50, '2025-10-01', NULL, NULL,
    N'Health and safety committee and representative',
    N'Comité et représentante ou représentant en santé et en sécurité',
    N'The law requires, in an establishment with 20 or more workers, a health and safety committee and a health and safety representative chosen by the workers.',
    N'La loi exige, dans un établissement de 20 travailleuses et travailleurs ou plus, un comité de santé et de sécurité et une représentante ou un représentant en santé et en sécurité que désignent les travailleuses et travailleurs.'),
('first_aid', 'safety', 60, '2000-01-01', NULL, NULL,
    N'First aid kits and first aiders',
    N'Trousses et secouristes',
    N'The regulation requires the employer to provide enough first aid kits, easy to reach and close to where people work, and at least one trained first aider for up to 50 workers present at the same time, 2 for 51 to 150, and one more for each additional 100. On a construction site the count starts at 10 workers.',
    N'Le règlement exige que l''employeur fournisse assez de trousses de premiers secours, faciles d''accès et près des lieux de travail, et au moins une personne secouriste formée pour au plus 50 travailleuses et travailleurs présents en même temps, 2 de 51 à 150, et une de plus par tranche de 100 additionnelle. Sur un chantier de construction, le calcul commence à 10 travailleuses et travailleurs.'),
('cnesst_registration', 'registration', 70, '2000-01-01', NULL, NULL,
    N'CNESST registration',
    N'Inscription à la CNESST',
    N'The law requires an employer to register with the CNESST within 60 days of its first worker''s first day of work, and to report its payroll each year so its workplace insurance premium can be set.',
    N'La loi exige que l''employeur s''inscrive à la CNESST dans les 60 jours suivant la première journée de travail de sa première embauche, et qu''il déclare ses salaires chaque année pour le calcul de sa cotisation.'),
('pay_equity', 'pay', 80, '1997-11-21', NULL, 60,
    N'Pay equity',
    N'Équité salariale',
    N'The Act requires an employer with an average of 10 or more employees to do a pay equity exercise and post its results, then to evaluate pay equity again every 5 years and post the results, file the employer''s pay equity statement (DEMES) with the CNESST, and keep the documents for 6 years.',
    N'La loi exige qu''un employeur ayant une moyenne de 10 personnes salariées ou plus réalise l''exercice d''équité salariale et en affiche les résultats, puis qu''il évalue le maintien de l''équité tous les 5 ans et en affiche les résultats, produise la Déclaration de l''employeur en matière d''équité salariale (DEMES) auprès de la CNESST et conserve les documents 6 ans.'),
('francization', 'language', 90, '2025-06-01', NULL, NULL,
    N'Register with the Office québécois de la langue française',
    N'Inscription à l''Office québécois de la langue française',
    N'A business that employs 25 or more people in Québec over a period of 6 months must register with the OQLF within the following 6 months and follow the francization process.',
    N'Une entreprise qui emploie 25 personnes ou plus au Québec pendant une période de 6 mois doit s''inscrire auprès de l''OQLF dans les 6 mois suivants et suivre la démarche de francisation.'),
('french_at_work', 'language', 100, '2022-06-01', NULL, NULL,
    N'French at work',
    N'Le français au travail',
    N'Written communications to your staff, job offers, employment contracts and the documents your employees need for their work must be available in French.',
    N'Les communications écrites au personnel, les offres d''emploi, les contrats de travail et les documents dont le personnel a besoin pour son travail doivent être offerts en français.'),
('privacy_officer', 'privacy', 110, '2022-09-22', NULL, 12,
    N'Person in charge of personal information',
    N'Responsable de la protection des renseignements personnels',
    N'Every business has a person in charge of protecting personal information: by default the person with the highest authority, who may delegate the role in writing. The law requires the business to publish that person''s title and contact details on its website, adopt rules for handling personal information and keep a register of every confidentiality incident.',
    N'Toute entreprise a une personne responsable de la protection des renseignements personnels : par défaut la personne ayant la plus haute autorité, qui peut déléguer cette fonction par écrit. La loi exige que l''entreprise publie le titre et les coordonnées de cette personne sur son site Web, adopte des règles encadrant les renseignements personnels et tienne un registre de tous les incidents de confidentialité.'),
('training_1pct', 'training', 120, '2015-01-01', NULL, 12,
    N'Invest 1% of payroll in training',
    N'Consacrer 1 % de la masse salariale à la formation',
    N'The law requires an employer whose payroll for the year is over $2 million to spend at least 1% of it on eligible training for its workforce, or to pay the difference to the skills development fund.',
    N'La loi exige que l''employeur dont la masse salariale de l''année dépasse 2 millions de dollars consacre au moins 1 % de celle-ci à des dépenses de formation admissibles, sinon qu''il verse la différence au Fonds de développement et de reconnaissance des compétences de la main-d''œuvre.');

MERGE [rules].[Obligation] AS [target]
USING @QcObligation AS [source]
ON [target].[JurisdictionCode] = 'QC' AND [target].[ObligationCode] = [source].[Code] AND [target].[EffectiveFrom] = [source].[EffectiveFrom]
WHEN MATCHED THEN
    UPDATE SET [Category] = [source].[Category], [SortOrder] = [source].[SortOrder], [EffectiveTo] = [source].[EffectiveTo],
               [ReviewMonths] = [source].[ReviewMonths], [TitleEn] = [source].[TitleEn], [TitleFr] = [source].[TitleFr],
               [SummaryEn] = [source].[SummaryEn], [SummaryFr] = [source].[SummaryFr]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([JurisdictionCode], [ObligationCode], [Category], [SortOrder], [EffectiveFrom], [EffectiveTo], [ReviewMonths],
            [TitleEn], [TitleFr], [SummaryEn], [SummaryFr])
    VALUES ('QC', [source].[Code], [source].[Category], [source].[SortOrder], [source].[EffectiveFrom], [source].[EffectiveTo],
            [source].[ReviewMonths], [source].[TitleEn], [source].[TitleFr], [source].[SummaryEn], [source].[SummaryFr]);

-- Conditions. Headcount thresholds use the bands below (the same answer options as Ontario).
DECLARE @QcBand TABLE ([Band] VARCHAR(10), [OptionCode] VARCHAR(40));
INSERT INTO @QcBand VALUES
    ('1-19', 'n1_5'), ('1-19', 'n6_9'), ('1-19', 'n10_19'),
    ('10+', 'n10_19'), ('10+', 'n20_24'), ('10+', 'n25_49'), ('10+', 'n50_99'), ('10+', 'n100_plus'),
    ('20+', 'n20_24'), ('20+', 'n25_49'), ('20+', 'n50_99'), ('20+', 'n100_plus'),
    ('25+', 'n25_49'), ('25+', 'n50_99'), ('25+', 'n100_plus');

DECLARE @QcCondition TABLE ([Code] VARCHAR(60), [QuestionCode] VARCHAR(40), [OptionCode] VARCHAR(40));
INSERT INTO @QcCondition ([Code], [QuestionCode], [OptionCode])
SELECT r.[Code], 'headcount', b.[OptionCode]
FROM (VALUES ('prevention_action_plan', '1-19'), ('hs_liaison_officer', '1-19'), ('prevention_program', '20+'),
             ('hs_committee', '20+'), ('pay_equity', '10+'), ('francization', '25+')) AS r ([Code], [Band])
JOIN @QcBand b ON b.[Band] = r.[Band];
INSERT INTO @QcCondition VALUES ('training_1pct', 'payroll_2m', 'yes');

DELETE c FROM [rules].[ObligationCondition] c
JOIN [rules].[Obligation] o ON o.[ObligationId] = c.[ObligationId]
WHERE o.[JurisdictionCode] = 'QC';

INSERT INTO [rules].[ObligationCondition] ([ObligationId], [JurisdictionCode], [QuestionCode], [OptionCode])
SELECT o.[ObligationId], 'QC', c.[QuestionCode], c.[OptionCode]
FROM @QcCondition c
JOIN [rules].[Obligation] o ON o.[JurisdictionCode] = 'QC' AND o.[ObligationCode] = c.[Code];

-- Sources, for every version of each code.
DECLARE @QcSource TABLE ([Code] VARCHAR(60), [SortOrder] INT, [TitleEn] NVARCHAR(300), [TitleFr] NVARCHAR(300), [UrlEn] NVARCHAR(500), [UrlFr] NVARCHAR(500));
DECLARE @Lnt NVARCHAR(500) = N'https://www.legisquebec.gouv.qc.ca/en/document/cs/N-1.1', @LntFr NVARCHAR(500) = N'https://www.legisquebec.gouv.qc.ca/fr/document/lc/N-1.1';
DECLARE @Lsst NVARCHAR(500) = N'https://www.legisquebec.gouv.qc.ca/en/document/cs/S-2.1', @LsstFr NVARCHAR(500) = N'https://www.legisquebec.gouv.qc.ca/fr/document/lc/S-2.1';
DECLARE @Mechanisms NVARCHAR(500) = N'https://www.cnesst.gouv.qc.ca/fr/prevention-securite/organiser-prevention/mesures-specifiques-etablissements/mecanismes-prevention-participation-etablissement';
DECLARE @Rmppe NVARCHAR(500) = N'https://www.quebec.ca/nouvelles/actualites/details/loi-modernisant-le-regime-de-sante-et-de-securite-du-travail-un-nouveau-reglement-favorisant-la-prevention-des-le-1er-octobre-2025-66137';
INSERT INTO @QcSource VALUES
    ('harassment_policy', 1, N'Act respecting labour standards, section 81.19', N'Loi sur les normes du travail, article 81.19', @Lnt, @LntFr),
    ('harassment_policy', 2, N'CNESST: Psychological harassment prevention and complaint policy', N'CNESST : Politique de prévention et de prise en charge du harcèlement psychologique', NULL, N'https://www.cnesst.gouv.qc.ca/fr/prevention-securite/milieu-travail-sain/harcelement-au-travail/politique-prevention-prise-en-charge-harcelement'),
    ('harassment_policy', 3, N'Regulation respecting the measures to prevent or put a stop to sexual violence (O.C. 741-2026, Gazette officielle du Québec, May 27, 2026; in force May 27, 2027, training from May 27, 2028)', N'Règlement concernant les mesures pour prévenir ou faire cesser une situation de violence à caractère sexuel (décret 741-2026, Gazette officielle du Québec, 27 mai 2026; en vigueur le 27 mai 2027, formation à compter du 27 mai 2028)', N'https://www.publicationsduquebec.gouv.qc.ca/fileadmin/gazette/pdf_encrypte/lois_reglements/2026A/108144.pdf', N'https://www.publicationsduquebec.gouv.qc.ca/fileadmin/gazette/pdf_encrypte/lois_reglements/2026F/88106.pdf'),
    ('prevention_action_plan', 1, N'CNESST: Prevention and participation mechanisms in establishments', N'CNESST : Mécanismes de prévention et de participation en établissement', NULL, @Mechanisms),
    ('prevention_action_plan', 2, N'Québec: New prevention regulation from October 1, 2025', N'Québec : un nouveau règlement favorisant la prévention dès le 1er octobre 2025', NULL, @Rmppe),
    ('prevention_action_plan', 3, N'Regulation respecting prevention and participation mechanisms in an establishment, section 4', N'Règlement sur les mécanismes de prévention et de participation en établissement, article 4', N'https://www.legisquebec.gouv.qc.ca/en/document/cr/S-2.1,%20r.%208.3', N'https://www.legisquebec.gouv.qc.ca/fr/document/rc/S-2.1,%20r.%208.3'),
    ('hs_liaison_officer', 1, N'CNESST: Prevention and participation mechanisms in establishments', N'CNESST : Mécanismes de prévention et de participation en établissement', NULL, @Mechanisms),
    ('prevention_program', 1, N'CNESST: Prevention program for an establishment', N'CNESST : Programme de prévention pour un établissement', NULL, N'https://www.cnesst.gouv.qc.ca/fr/prevention-securite/organiser-prevention/mesures-specifiques-etablissements/appliquer-mecanismes-prevention-participation/mecanismes-prevention/faire-programme-prevention/programme-prevention-etablissement'),
    ('prevention_program', 2, N'Act respecting occupational health and safety', N'Loi sur la santé et la sécurité du travail', @Lsst, @LsstFr),
    ('prevention_program', 3, N'Regulation respecting prevention and participation mechanisms in an establishment, section 4', N'Règlement sur les mécanismes de prévention et de participation en établissement, article 4', N'https://www.legisquebec.gouv.qc.ca/en/document/cr/S-2.1,%20r.%208.3', N'https://www.legisquebec.gouv.qc.ca/fr/document/rc/S-2.1,%20r.%208.3'),
    ('hs_committee', 1, N'CNESST: Prevention and participation mechanisms in establishments', N'CNESST : Mécanismes de prévention et de participation en établissement', NULL, @Mechanisms),
    ('hs_committee', 2, N'Act respecting occupational health and safety', N'Loi sur la santé et la sécurité du travail', @Lsst, @LsstFr),
    ('first_aid', 1, N'Regulation respecting minimum standards of first aid and first-aid services', N'Règlement sur les normes minimales de premiers secours et de premiers soins', N'https://www.legisquebec.gouv.qc.ca/en/document/cr/A-3.001,%20r.%2010', N'https://www.legisquebec.gouv.qc.ca/fr/document/rc/A-3.001,%20r.%2010'),
    ('first_aid', 2, N'CNESST: First aid equipment', N'CNESST : Matériel de premiers secours', NULL, N'https://www.cnesst.gouv.qc.ca/fr/prevention-securite/secourisme-en-milieu-travail/materiel-premiers-secours'),
    ('cnesst_registration', 1, N'CNESST: Employer rights and obligations', N'CNESST : Droits et obligations des employeurs', NULL, N'https://www.cnesst.gouv.qc.ca/fr/organisation/cnesst/droits-obligations-pour-tous-en-matiere-travail/droits-obligations-employeurs'),
    ('cnesst_registration', 2, N'Act respecting industrial accidents and occupational diseases, section 290', N'Loi sur les accidents du travail et les maladies professionnelles, article 290', N'https://www.legisquebec.gouv.qc.ca/en/document/cs/A-3.001', N'https://www.legisquebec.gouv.qc.ca/fr/document/lc/A-3.001'),
    ('pay_equity', 1, N'Pay Equity Act', N'Loi sur l''équité salariale', N'https://www.legisquebec.gouv.qc.ca/en/document/cs/E-12.001', N'https://www.legisquebec.gouv.qc.ca/fr/document/lc/E-12.001'),
    ('pay_equity', 2, N'CNESST: Employer''s pay equity statement (DEMES)', N'CNESST : Déclaration de l''employeur en matière d''équité salariale (DEMES)', NULL, N'https://www.cnesst.gouv.qc.ca/fr/entrevues/declaration-employeur-equite-salariale'),
    ('francization', 1, N'Charter of the French language', N'Charte de la langue française', N'https://www.legisquebec.gouv.qc.ca/en/document/cs/C-11', N'https://www.legisquebec.gouv.qc.ca/fr/document/lc/C-11'),
    ('francization', 2, N'Québec: Businesses with 25 to 49 employees are invited to register with the OQLF', N'Québec : les entreprises employant de 25 à 49 personnes sont invitées à s''inscrire à l''OQLF', NULL, N'https://www.quebec.ca/nouvelles/actualites/details/demarche-de-francisation-les-entreprises-employant-de-25-a-49-personnes-sont-invitees-a-sinscrire-a-loffice-quebecois-de-la-langue-francaise-sans-attendre-55609'),
    ('french_at_work', 1, N'Charter of the French language, chapter VI (language of labour relations)', N'Charte de la langue française, chapitre VI (langue du travail)', N'https://www.legisquebec.gouv.qc.ca/en/document/cs/C-11', N'https://www.legisquebec.gouv.qc.ca/fr/document/lc/C-11'),
    ('french_at_work', 2, N'Québec: Obligations of businesses as employers regarding the French language', N'Québec : Obligations des entreprises en tant qu''employeurs en matière de langue française', NULL, N'https://www.quebec.ca/culture/langue-francaise/exercer-droits-langue-francaise/obligations'),
    ('privacy_officer', 1, N'Act respecting the protection of personal information in the private sector, sections 3.1 to 3.8', N'Loi sur la protection des renseignements personnels dans le secteur privé, articles 3.1 à 3.8', N'https://www.legisquebec.gouv.qc.ca/en/document/cs/P-39.1', N'https://www.legisquebec.gouv.qc.ca/fr/document/lc/P-39.1'),
    ('privacy_officer', 2, N'Commission d''accès à l''information', N'Commission d''accès à l''information', NULL, N'https://www.cai.gouv.qc.ca/'),
    ('training_1pct', 1, N'Revenu Québec: Contribution to the Workforce Skills Development and Recognition Fund', N'Revenu Québec : Cotisation au Fonds de développement et de reconnaissance des compétences de la main-d''œuvre', NULL, N'https://www.revenuquebec.ca/fr/entreprises/retenues-a-la-source-et-cotisations-de-lemployeur/calcul-des-retenues-et-des-cotisations/fonds-de-developpement-et-de-reconnaissance-des-competences-de-la-main-doeuvre/'),
    ('training_1pct', 2, N'Act to promote workforce skills development and recognition', N'Loi favorisant le développement et la reconnaissance des compétences de la main-d''œuvre', N'https://www.legisquebec.gouv.qc.ca/en/document/cs/D-8.3', N'https://www.legisquebec.gouv.qc.ca/fr/document/lc/D-8.3');

DELETE s FROM [rules].[ObligationSource] s
JOIN [rules].[Obligation] o ON o.[ObligationId] = s.[ObligationId]
WHERE o.[JurisdictionCode] = 'QC';

INSERT INTO [rules].[ObligationSource] ([ObligationId], [SortOrder], [TitleEn], [TitleFr], [UrlEn], [UrlFr])
SELECT o.[ObligationId], s.[SortOrder], s.[TitleEn], s.[TitleFr], COALESCE(s.[UrlEn], s.[UrlFr]), s.[UrlFr]
FROM @QcSource s
JOIN [rules].[Obligation] o ON o.[JurisdictionCode] = 'QC' AND o.[ObligationCode] = s.[Code];
