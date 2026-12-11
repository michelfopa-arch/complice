-- Ontario policy templates (AD-6). Written from the Occupational Health and Safety Act and the
-- ministry's code of practice, and from the Employment Standards Act, 2000 (sections 21.1.2 and 41.1.1)
-- and the ministry's guide, December 2026. Information and tools, not legal advice.
-- {{prepared_on}} is filled by the app: the date of the business's first adoption of the template.
-- No GO statements: this file is included by :r. Safe to run again.
--
-- A published version never changes: its row is inserted once and later runs leave it alone.
-- To change a text, add a new version (new VersionLabel and PublishedOn) with its fields, and say why in
-- ChangeSummaryEn/Fr: businesses on an earlier version read it before adopting the new one.
-- PublishedOn may be a later date: businesses see the version announced, and it becomes current that day.

DECLARE @Template TABLE ([Code] VARCHAR(60), [ObligationCode] VARCHAR(60), [SortOrder] INT, [TitleEn] NVARCHAR(200), [TitleFr] NVARCHAR(200));
INSERT INTO @Template VALUES
    ('ohs_policy',        'ohs_policy',        10, N'Health and safety policy',     N'Politique de santé et de sécurité au travail'),
    ('violence_policy',   'violence_policy',   20, N'Workplace violence policy',    N'Politique sur la violence au travail'),
    ('harassment_policy', 'harassment_policy', 30, N'Workplace harassment policy',  N'Politique sur le harcèlement au travail'),
    ('disconnect_policy', 'disconnect_policy', 40, N'Policy on disconnecting from work', N'Politique sur la déconnexion du travail'),
    ('monitoring_policy', 'monitoring_policy', 50, N'Electronic monitoring policy', N'Politique sur la surveillance électronique');

MERGE [rules].[Template] AS [target]
USING @Template AS [source]
ON [target].[JurisdictionCode] = 'ON' AND [target].[TemplateCode] = [source].[Code]
WHEN MATCHED THEN
    UPDATE SET [ObligationCode] = [source].[ObligationCode], [SortOrder] = [source].[SortOrder],
               [TitleEn] = [source].[TitleEn], [TitleFr] = [source].[TitleFr]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([JurisdictionCode], [TemplateCode], [ObligationCode], [SortOrder], [TitleEn], [TitleFr])
    VALUES ('ON', [source].[Code], [source].[ObligationCode], [source].[SortOrder], [source].[TitleEn], [source].[TitleFr]);

DECLARE @TemplateVersion TABLE
(
    [Code] VARCHAR(60), [VersionLabel] VARCHAR(20), [PublishedOn] DATE, [BodyEn] NVARCHAR(MAX), [BodyFr] NVARCHAR(MAX),
    [ChangeSummaryEn] NVARCHAR(1000) NULL, [ChangeSummaryFr] NVARCHAR(1000) NULL
);
INSERT INTO @TemplateVersion ([Code], [VersionLabel], [PublishedOn], [BodyEn], [BodyFr]) VALUES
('ohs_policy', '2026.1', '2026-12-01',
N'## Health and Safety Policy
{{business_name}} is committed to the health and safety of its workers. Protecting workers from injury and occupational illness is a priority and a responsibility we all share.
## Responsibilities
Management will provide a safe workplace and the equipment, training and information workers need, and will comply with the Occupational Health and Safety Act and its regulations.
Supervisors will make sure workers follow safe work practices, use the required protective equipment and know the hazards of their work.
Workers will work safely, use the equipment and protective devices required, and report hazards, injuries and incidents to their supervisor right away.
## Working together
Every worker has the right to know about the hazards of their work, to take part in health and safety through the health and safety representative or joint health and safety committee where there is one, and to refuse work they believe is unsafe.
## Review
This policy is posted in the workplace and will be reviewed at least once a year.
Signed by {{signed_by_name}}, {{signed_by_title}}, on {{adopted_on}}.',
N'## Politique de santé et de sécurité au travail
{{business_name}} s''engage envers la santé et la sécurité de ses travailleurs. La protection des travailleurs contre les blessures et les maladies professionnelles est une priorité et une responsabilité que nous partageons tous.
## Responsabilités
La direction fournira un lieu de travail sécuritaire ainsi que l''équipement, la formation et l''information dont les travailleurs ont besoin, et se conformera à la Loi sur la santé et la sécurité au travail et à ses règlements.
Les superviseurs veilleront à ce que les travailleurs suivent des méthodes de travail sécuritaires, utilisent l''équipement de protection requis et connaissent les dangers de leur travail.
Les travailleurs travailleront de façon sécuritaire, utiliseront l''équipement et les dispositifs de protection requis et signaleront immédiatement les dangers, les blessures et les incidents à leur superviseur.
## Travailler ensemble
Chaque travailleur a le droit de connaître les dangers de son travail, de participer à la santé et à la sécurité par l''entremise du délégué à la santé et à la sécurité ou du comité mixte sur la santé et la sécurité, s''il y en a un, et de refuser un travail qu''il croit dangereux.
## Révision
Cette politique est affichée au travail et sera révisée au moins une fois par année.
Signé par {{signed_by_name}}, {{signed_by_title}}, le {{adopted_on}}.'),

('violence_policy', '2026.1', '2026-12-01',
N'## Workplace Violence Policy
{{business_name}} is committed to protecting workers from workplace violence. Violence by anyone, including workers, supervisors, customers, clients or visitors, will not be tolerated.
## What is workplace violence
Workplace violence means:
- the exercise of physical force by a person against a worker, in a workplace, that causes or could cause physical injury to the worker;
- an attempt to exercise physical force against a worker, in a workplace, that could cause physical injury to the worker;
- a statement or behaviour that a worker could reasonably interpret as a threat to exercise physical force against the worker, in a workplace, that could cause physical injury to the worker.
## Assessing the risks
We assess the risks of workplace violence that may arise from the nature of the workplace, the type of work and the conditions of work, and we assess them again as often as necessary. We share the results with the joint health and safety committee or the health and safety representative, or with the workers if there is neither.
## Getting help right away
If violence happens or is about to happen, call {{emergency_contact}} and alert {{report_to_name}}, {{report_to_title}}. Move away from the danger if you can.
## Reporting
Report every incident, threat or concern about workplace violence to {{report_to_name}}, {{report_to_title}}, as soon as possible. Reports can be made verbally or in writing.
## Investigation
Every incident or complaint will be investigated promptly. We will take corrective action to prevent it from happening again and will inform the people involved of the outcome, as appropriate.
## Domestic violence
If we become aware, or ought reasonably to be aware, that domestic violence that would likely expose a worker to physical injury may occur in the workplace, we will take every precaution reasonable in the circumstances to protect the worker.
## Review
This policy will be reviewed at least once a year, and the program that carries it out will be kept up to date.
Signed by {{signed_by_name}}, {{signed_by_title}}, on {{adopted_on}}.',
N'## Politique sur la violence au travail
{{business_name}} s''engage à protéger les travailleurs contre la violence au travail. La violence de quiconque, y compris des travailleurs, des superviseurs, des clients ou des visiteurs, ne sera pas tolérée.
## Qu''est-ce que la violence au travail
La violence au travail s''entend :
- de l''emploi par une personne contre un travailleur, dans un lieu de travail, d''une force physique qui lui cause ou pourrait lui causer un préjudice corporel;
- d''une tentative d''employer contre un travailleur, dans un lieu de travail, une force physique qui pourrait lui causer un préjudice corporel;
- d''une déclaration ou d''un comportement qu''un travailleur peut raisonnablement interpréter comme une menace d''employer contre lui, dans un lieu de travail, une force physique qui pourrait lui causer un préjudice corporel.
## Évaluation des risques
Nous évaluons les risques de violence au travail qui peuvent découler de la nature du lieu de travail, du genre de travail et des conditions de travail, et nous les réévaluons aussi souvent que nécessaire. Nous communiquons les résultats au comité mixte sur la santé et la sécurité ou au délégué à la santé et à la sécurité, ou aux travailleurs s''il n''y a ni l''un ni l''autre.
## Obtenir de l''aide immédiatement
Si de la violence se produit ou est sur le point de se produire, appelez le {{emergency_contact}} et prévenez {{report_to_name}}, {{report_to_title}}. Éloignez-vous du danger si vous le pouvez.
## Signalement
Signalez dès que possible tout incident, toute menace ou toute inquiétude liée à la violence au travail à {{report_to_name}}, {{report_to_title}}. Le signalement peut se faire verbalement ou par écrit.
## Enquête
Chaque incident ou plainte fera l''objet d''une enquête rapide. Nous prendrons des mesures correctives pour éviter qu''il ne se reproduise et informerons les personnes concernées du résultat, selon le cas.
## Violence familiale
Si nous apprenons, ou devrions raisonnablement savoir, que de la violence familiale susceptible d''exposer un travailleur à un préjudice corporel peut se produire au travail, nous prendrons toutes les précautions raisonnables dans les circonstances pour protéger ce travailleur.
## Révision
Cette politique sera révisée au moins une fois par année, et le programme qui l''applique sera tenu à jour.
Signé par {{signed_by_name}}, {{signed_by_title}}, le {{adopted_on}}.'),

('harassment_policy', '2026.1', '2026-12-01',
N'## Workplace Harassment Policy
{{business_name}} is committed to a workplace free of harassment, including sexual harassment. Harassment by or against any worker, supervisor, manager, customer, client or visitor will not be tolerated.
## What is workplace harassment
Workplace harassment means engaging in a course of vexatious comment or conduct against a worker in a workplace that is known or ought reasonably to be known to be unwelcome. It includes workplace sexual harassment, and it can happen in person or virtually, for example by email, text message or social media.
Workplace sexual harassment means engaging in a course of vexatious comment or conduct against a worker because of sex, sexual orientation, gender identity or gender expression, where it is known or ought reasonably to be known to be unwelcome. It also means a sexual solicitation or advance made by a person in a position to confer, grant or deny a benefit or advancement to the worker, where that person knows or ought reasonably to know it is unwelcome.
Reasonable action taken by the employer or a supervisor to manage and direct workers or the workplace is not workplace harassment.
## How to report
Report any incident or complaint of harassment to {{report_to_name}}, {{report_to_title}}. If that person is the alleged harasser, report to {{alternate_name}}, {{alternate_title}}.
Reports can be made verbally or in writing. If you can, say what happened, when and where, who was involved and who saw it.
## Investigation
Every incident or complaint will be investigated promptly, in a way that suits the circumstances. The alleged harasser will never conduct the investigation or be in charge of the person who does.
Information about a complaint, including the names of the people involved, will not be disclosed unless it is necessary to investigate or take corrective action, or the law requires it.
The worker who complained and the alleged harasser, if a worker, will be told in writing the results of the investigation and any corrective action taken.
## No reprisal
No one will be punished or threatened for reporting harassment in good faith or for taking part in an investigation.
## Review
This policy and the program that carries it out will be reviewed at least once a year.
Signed by {{signed_by_name}}, {{signed_by_title}}, on {{adopted_on}}.',
N'## Politique sur le harcèlement au travail
{{business_name}} s''engage à offrir un milieu de travail exempt de harcèlement, y compris de harcèlement sexuel. Le harcèlement par ou envers un travailleur, un superviseur, un gestionnaire, un client ou un visiteur ne sera pas toléré.
## Qu''est-ce que le harcèlement au travail
Le harcèlement au travail s''entend du fait d''adopter, contre un travailleur dans un lieu de travail, une ligne de conduite caractérisée par des remarques ou des gestes vexatoires que l''on sait ou devrait raisonnablement savoir importuns. Il comprend le harcèlement sexuel au travail et peut se produire en personne ou virtuellement, par exemple par courriel, texto ou médias sociaux.
Le harcèlement sexuel au travail s''entend du fait d''adopter, contre un travailleur, une ligne de conduite caractérisée par des remarques ou des gestes vexatoires en raison du sexe, de l''orientation sexuelle, de l''identité de genre ou de l''expression de genre, lorsque l''on sait ou devrait raisonnablement savoir que ces remarques ou gestes sont importuns. Il s''entend aussi d''une sollicitation ou d''une avance sexuelle faite par une personne en mesure d''accorder ou de refuser au travailleur un avantage ou une promotion, lorsqu''elle sait ou devrait raisonnablement savoir qu''elle est importune.
Une mesure raisonnable prise par l''employeur ou un superviseur pour gérer et diriger les travailleurs ou le lieu de travail ne constitue pas du harcèlement au travail.
## Comment signaler
Signalez tout incident ou toute plainte de harcèlement à {{report_to_name}}, {{report_to_title}}. Si cette personne est l''auteur présumé du harcèlement, adressez-vous à {{alternate_name}}, {{alternate_title}}.
Le signalement peut se faire verbalement ou par écrit. Si possible, indiquez ce qui s''est passé, quand et où, les personnes concernées et les témoins.
## Enquête
Chaque incident ou plainte fera l''objet d''une enquête rapide et adaptée aux circonstances. L''auteur présumé du harcèlement ne mènera jamais l''enquête et ne sera jamais le supérieur de la personne qui la mène.
Les renseignements sur une plainte, y compris le nom des personnes concernées, ne seront divulgués que si cela est nécessaire pour enquêter ou prendre des mesures correctives, ou si la loi l''exige.
Le travailleur qui a porté plainte et l''auteur présumé du harcèlement, s''il est un travailleur, seront informés par écrit des résultats de l''enquête et de toute mesure corrective prise.
## Aucunes représailles
Personne ne sera puni ni menacé pour avoir signalé du harcèlement de bonne foi ou pour avoir participé à une enquête.
## Révision
Cette politique et le programme qui l''applique seront révisés au moins une fois par année.
Signé par {{signed_by_name}}, {{signed_by_title}}, le {{adopted_on}}.'),

('disconnect_policy', '2026.1', '2026-12-10',
N'## Policy on Disconnecting from Work
{{business_name}} values the time its employees spend away from work. This policy explains what we expect about work emails, calls and messages outside working hours.
## Who this policy covers
This policy applies to every employee of {{business_name}} in Ontario, including managers and executives.
## What disconnecting from work means
Disconnecting from work means not taking part in work-related communications, such as emails, phone calls, video calls or sending or reading other messages, so as to be free from performing work.
## Outside working hours
Employees are not expected to read or answer work emails, calls or messages outside their working hours, or during vacation, public holidays, leaves and other time off.
We contact employees outside their working hours only in an emergency, or when they are scheduled to be on call.
Managers avoid sending work messages outside working hours. A message sent outside working hours does not need an answer before the person''s next working day, unless it is an emergency.
## Your other rights
This policy does not reduce any right under the Employment Standards Act, 2000, such as the rules on hours of work, overtime, eating periods, vacation and public holidays, or under your employment contract.
## Questions
Questions about this policy can be sent to {{contact_name}}, {{contact_title}}.
## Copies and records
Each employee receives a copy of this policy within 30 days of it being prepared or changed. New employees receive a copy within 30 days of starting. We keep a copy of every version for three years after it is no longer in effect.
Policy prepared on {{prepared_on}}. This version is dated {{adopted_on}}. Approved by {{signed_by_name}}, {{signed_by_title}}.',
N'## Politique sur la déconnexion du travail
{{business_name}} accorde de l''importance au temps que ses employés passent hors du travail. Cette politique explique ce que nous attendons au sujet des courriels, des appels et des messages de travail en dehors des heures de travail.
## Personnes visées
Cette politique s''applique à tous les employés de {{business_name}} en Ontario, y compris les gestionnaires et les cadres.
## Ce que veut dire se déconnecter du travail
Se déconnecter du travail, c''est ne pas participer à des communications liées au travail, comme des courriels, des appels téléphoniques, des appels vidéo ou l''envoi ou la lecture d''autres messages, afin d''être libéré de l''exécution du travail.
## En dehors des heures de travail
Les employés n''ont pas à lire les courriels, les appels ou les messages de travail ni à y répondre en dehors de leurs heures de travail, ni pendant leurs vacances, les jours fériés, leurs congés et leurs autres temps libres.
Nous communiquons avec les employés en dehors de leurs heures de travail seulement en cas d''urgence ou lorsqu''ils sont de garde selon l''horaire.
Les gestionnaires évitent d''envoyer des messages de travail en dehors des heures de travail. Un message envoyé en dehors des heures de travail n''a pas à recevoir de réponse avant le jour de travail suivant de la personne, sauf en cas d''urgence.
## Vos autres droits
Cette politique ne réduit aucun droit prévu par la Loi de 2000 sur les normes d''emploi, comme les règles sur les heures de travail, les heures supplémentaires, les pauses-repas, les vacances et les jours fériés, ni par votre contrat de travail.
## Questions
Les questions sur cette politique peuvent être adressées à {{contact_name}}, {{contact_title}}.
## Copies et registres
Chaque employé reçoit une copie de cette politique dans les 30 jours suivant sa préparation ou sa modification. Les nouveaux employés en reçoivent une copie dans les 30 jours suivant leur entrée en fonction. Nous conservons une copie de chaque version pendant trois ans après qu''elle a cessé d''être en vigueur.
Politique préparée le {{prepared_on}}. Cette version est datée du {{adopted_on}}. Approuvée par {{signed_by_name}}, {{signed_by_title}}.'),

('monitoring_policy', '2026.1', '2026-12-10',
N'## Electronic Monitoring Policy
This policy explains whether and how {{business_name}} electronically monitors its employees, and how it may use the information collected.
## Who this policy covers
This policy applies to every employee of {{business_name}} in Ontario, including managers and executives, whether they work at the workplace, from home or both.
## How we monitor
{{methods}}
## When we monitor
{{circumstances}}
## How we may use the information
{{purposes}}
## Questions
Questions about this policy can be sent to {{contact_name}}, {{contact_title}}.
## Copies and records
Each employee receives a copy of this policy within 30 days of it being prepared or changed. New employees receive a copy within 30 days of starting. We keep a copy of every version for three years after it is no longer in effect.
Policy prepared on {{prepared_on}}. This version is dated {{adopted_on}}. Approved by {{signed_by_name}}, {{signed_by_title}}.',
N'## Politique sur la surveillance électronique
Cette politique explique si et comment {{business_name}} surveille électroniquement ses employés, et comment elle peut utiliser les renseignements recueillis.
## Personnes visées
Cette politique s''applique à tous les employés de {{business_name}} en Ontario, y compris les gestionnaires et les cadres, qu''ils travaillent au lieu de travail, à domicile ou les deux.
## Comment nous surveillons
{{methods}}
## Quand nous surveillons
{{circumstances}}
## Comment nous pouvons utiliser les renseignements
{{purposes}}
## Questions
Les questions sur cette politique peuvent être adressées à {{contact_name}}, {{contact_title}}.
## Copies et registres
Chaque employé reçoit une copie de cette politique dans les 30 jours suivant sa préparation ou sa modification. Les nouveaux employés en reçoivent une copie dans les 30 jours suivant leur entrée en fonction. Nous conservons une copie de chaque version pendant trois ans après qu''elle a cessé d''être en vigueur.
Politique préparée le {{prepared_on}}. Cette version est datée du {{adopted_on}}. Approuvée par {{signed_by_name}}, {{signed_by_title}}.');

-- Insert-only: a version that exists is never changed.
INSERT INTO [rules].[TemplateVersion] ([TemplateId], [VersionLabel], [PublishedOn], [BodyEn], [BodyFr], [ChangeSummaryEn], [ChangeSummaryFr])
SELECT t.[TemplateId], v.[VersionLabel], v.[PublishedOn], v.[BodyEn], v.[BodyFr], v.[ChangeSummaryEn], v.[ChangeSummaryFr]
FROM @TemplateVersion v
JOIN [rules].[Template] t ON t.[JurisdictionCode] = 'ON' AND t.[TemplateCode] = v.[Code]
WHERE NOT EXISTS (SELECT 1 FROM [rules].[TemplateVersion] x WHERE x.[TemplateId] = t.[TemplateId] AND x.[VersionLabel] = v.[VersionLabel]);

DECLARE @TemplateField TABLE
(
    [Code] VARCHAR(60), [VersionLabel] VARCHAR(20), [FieldCode] VARCHAR(40), [SortOrder] INT,
    [LabelEn] NVARCHAR(200), [LabelFr] NVARCHAR(200), [HintEn] NVARCHAR(300), [HintFr] NVARCHAR(300),
    [IsRequired] BIT, [MaxLength] INT, [DefaultValue] NVARCHAR(200)
);
DECLARE @SignedByHintEn NVARCHAR(300) = N'The highest level of management, for example the owner.';
DECLARE @SignedByHintFr NVARCHAR(300) = N'La plus haute direction, par exemple le propriétaire.';
DECLARE @ReportToHintEn NVARCHAR(300) = N'Usually the owner or the manager.';
DECLARE @ReportToHintFr NVARCHAR(300) = N'Habituellement le propriétaire ou le gestionnaire.';
INSERT INTO @TemplateField VALUES
    ('ohs_policy', '2026.1', 'signed_by_name',  10, N'Signed by (name)', N'Signé par (nom)', @SignedByHintEn, @SignedByHintFr, 1, 100, NULL),
    ('ohs_policy', '2026.1', 'signed_by_title', 20, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),

    ('violence_policy', '2026.1', 'report_to_name',    10, N'Who receives reports (name)', N'Personne qui reçoit les signalements (nom)', @ReportToHintEn, @ReportToHintFr, 1, 100, NULL),
    ('violence_policy', '2026.1', 'report_to_title',   20, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),
    ('violence_policy', '2026.1', 'emergency_contact', 30, N'Emergency number', N'Numéro d''urgence', N'Usually 911.', N'Habituellement le 911.', 1, 50, N'911'),
    ('violence_policy', '2026.1', 'signed_by_name',    40, N'Signed by (name)', N'Signé par (nom)', @SignedByHintEn, @SignedByHintFr, 1, 100, NULL),
    ('violence_policy', '2026.1', 'signed_by_title',   50, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),

    ('harassment_policy', '2026.1', 'report_to_name',  10, N'Who receives reports (name)', N'Personne qui reçoit les signalements (nom)', @ReportToHintEn, @ReportToHintFr, 1, 100, NULL),
    ('harassment_policy', '2026.1', 'report_to_title', 20, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),
    ('harassment_policy', '2026.1', 'alternate_name',  30, N'Second person, if the first is the alleged harasser (name)', N'Deuxième personne, si la première est l''auteur présumé (nom)', N'Someone not under the first person''s authority, or an outside person such as your accountant.', N'Une personne qui ne relève pas de la première, ou une personne externe comme votre comptable.', 1, 100, NULL),
    ('harassment_policy', '2026.1', 'alternate_title', 40, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),
    ('harassment_policy', '2026.1', 'signed_by_name',  50, N'Signed by (name)', N'Signé par (nom)', @SignedByHintEn, @SignedByHintFr, 1, 100, NULL),
    ('harassment_policy', '2026.1', 'signed_by_title', 60, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),

    ('disconnect_policy', '2026.1', 'contact_name',    10, N'Who answers questions about the policy (name)', N'Personne qui répond aux questions sur la politique (nom)', @ReportToHintEn, @ReportToHintFr, 1, 100, NULL),
    ('disconnect_policy', '2026.1', 'contact_title',   20, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),
    ('disconnect_policy', '2026.1', 'signed_by_name',  30, N'Approved by (name)', N'Approuvée par (nom)', @SignedByHintEn, @SignedByHintFr, 1, 100, NULL),
    ('disconnect_policy', '2026.1', 'signed_by_title', 40, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),

    ('monitoring_policy', '2026.1', 'methods',         10, N'How you monitor employees electronically', N'Comment vous surveillez électroniquement les employés',
        N'For example: security cameras at the entrance and cash; door access cards; GPS in company vehicles; software logging use of company computers and email. If none, write: We do not electronically monitor our employees.',
        N'Par exemple : caméras à l''entrée et à la caisse; cartes d''accès; GPS dans les véhicules; logiciel qui enregistre l''utilisation des ordinateurs et des courriels. Sinon, écrivez : Nous ne surveillons pas électroniquement nos employés.', 1, 800, NULL),
    ('monitoring_policy', '2026.1', 'circumstances',   20, N'When you monitor', N'Quand vous surveillez',
        N'For example: cameras record at all times; GPS is on during shifts; email is reviewed only to investigate a complaint. If you do not monitor, write: Not applicable.',
        N'Par exemple : les caméras enregistrent en tout temps; le GPS est actif pendant les quarts; les courriels ne sont consultés que pour enquêter sur une plainte. Sinon, écrivez : Sans objet.', 1, 800, NULL),
    ('monitoring_policy', '2026.1', 'purposes',        30, N'Why you monitor and how you may use the information', N'Pourquoi vous surveillez et comment vous pouvez utiliser les renseignements',
        N'For example: safety of staff and customers, preventing theft, investigating incidents or complaints, and discipline if misconduct is found. If you do not monitor, write: Not applicable.',
        N'Par exemple : sécurité du personnel et des clients, prévention du vol, enquêtes sur des incidents ou des plaintes, et mesures disciplinaires en cas d''inconduite. Sinon, écrivez : Sans objet.', 1, 800, NULL),
    ('monitoring_policy', '2026.1', 'contact_name',    40, N'Who answers questions about the policy (name)', N'Personne qui répond aux questions sur la politique (nom)', @ReportToHintEn, @ReportToHintFr, 1, 100, NULL),
    ('monitoring_policy', '2026.1', 'contact_title',   50, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),
    ('monitoring_policy', '2026.1', 'signed_by_name',  60, N'Approved by (name)', N'Approuvée par (nom)', @SignedByHintEn, @SignedByHintFr, 1, 100, NULL),
    ('monitoring_policy', '2026.1', 'signed_by_title', 70, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL);

INSERT INTO [rules].[TemplateField] ([TemplateVersionId], [FieldCode], [SortOrder], [LabelEn], [LabelFr], [HintEn], [HintFr], [IsRequired], [MaxLength], [DefaultValue])
SELECT v.[TemplateVersionId], f.[FieldCode], f.[SortOrder], f.[LabelEn], f.[LabelFr], f.[HintEn], f.[HintFr], f.[IsRequired], f.[MaxLength], f.[DefaultValue]
FROM @TemplateField f
JOIN [rules].[Template] t ON t.[JurisdictionCode] = 'ON' AND t.[TemplateCode] = f.[Code]
JOIN [rules].[TemplateVersion] v ON v.[TemplateId] = t.[TemplateId] AND v.[VersionLabel] = f.[VersionLabel]
WHERE NOT EXISTS (SELECT 1 FROM [rules].[TemplateField] x WHERE x.[TemplateVersionId] = v.[TemplateVersionId] AND x.[FieldCode] = f.[FieldCode]);

-- Answers that are words to translate get an English and a French box. Names and numbers stay one box.
-- This flag only changes the form, not the published text, so it is set on existing versions too.
DECLARE @Translatable TABLE ([FieldCode] VARCHAR(40) PRIMARY KEY);
INSERT INTO @Translatable VALUES
    ('signed_by_title'), ('report_to_title'), ('alternate_title'), ('contact_title'),
    ('methods'), ('circumstances'), ('purposes');

UPDATE f SET [IsTranslatable] = CASE WHEN x.[FieldCode] IS NULL THEN 0 ELSE 1 END
FROM [rules].[TemplateField] f
JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = f.[TemplateVersionId]
JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId] AND t.[JurisdictionCode] = 'ON'
LEFT JOIN @Translatable x ON x.[FieldCode] = f.[FieldCode]
WHERE f.[IsTranslatable] <> CASE WHEN x.[FieldCode] IS NULL THEN 0 ELSE 1 END;
