-- Québec policy templates (AD-6, roadmap #29), French first. Written from the Act respecting labour standards
-- (s. 81.18 and 81.19, as listed by the CNESST), the Act respecting occupational health and safety, the private-sector
-- privacy act as amended by Law 25 (s. 3.1 to 3.8, 8, 27, 28.1, 17 and 32; roadmap #32) and the
-- CNESST pages on the prevention program and the action plan, December 2026. Information and tools, not legal advice.
-- No GO statements: this file is included by :r. Safe to run again. Its variables are prefixed Qc so they never
-- clash with the Ontario file in the same batch.
--
-- A published version never changes: its row is inserted once and later runs leave it alone.
-- To change a text, add a new version (new VersionLabel and PublishedOn) with its fields, and say why in
-- ChangeSummaryEn/Fr. A blank alone on its line ({{risks}}) prints one line of the answer per line; an answer
-- line starting with "- " is a list item (TemplateRenderer).

-- QA2-016: each title is the heading of the document itself, so the signing email names what the person will find.
DECLARE @QcTemplate TABLE ([Code] VARCHAR(60), [ObligationCode] VARCHAR(60), [SortOrder] INT, [TitleEn] NVARCHAR(200), [TitleFr] NVARCHAR(200));
INSERT INTO @QcTemplate VALUES
    ('harassment_policy',      'harassment_policy',      10, N'Psychological harassment prevention and complaint processing policy', N'Politique de prévention et de prise en charge des situations de harcèlement psychologique'),
    ('prevention_action_plan', 'prevention_action_plan', 20, N'Health and safety action plan',                         N'Plan d''action en santé et en sécurité du travail'),
    ('prevention_program',     'prevention_program',     30, N'Prevention program',                                    N'Programme de prévention'),
    ('privacy_policy',         'privacy_officer',        40, N'Personal information governance policy',                N'Politique de gouvernance en matière de protection des renseignements personnels');

MERGE [rules].[Template] AS [target]
USING @QcTemplate AS [source]
ON [target].[JurisdictionCode] = 'QC' AND [target].[TemplateCode] = [source].[Code]
WHEN MATCHED THEN
    UPDATE SET [ObligationCode] = [source].[ObligationCode], [SortOrder] = [source].[SortOrder],
               [TitleEn] = [source].[TitleEn], [TitleFr] = [source].[TitleFr]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([JurisdictionCode], [TemplateCode], [ObligationCode], [SortOrder], [TitleEn], [TitleFr])
    VALUES ('QC', [source].[Code], [source].[ObligationCode], [source].[SortOrder], [source].[TitleEn], [source].[TitleFr]);

DECLARE @QcTemplateVersion TABLE
(
    [Code] VARCHAR(60), [VersionLabel] VARCHAR(20), [PublishedOn] DATE, [BodyEn] NVARCHAR(MAX), [BodyFr] NVARCHAR(MAX)
);
INSERT INTO @QcTemplateVersion ([Code], [VersionLabel], [PublishedOn], [BodyEn], [BodyFr]) VALUES
('harassment_policy', '2026.1', '2026-12-12',
N'## Psychological Harassment Prevention and Complaint Processing Policy
{{business_name}} is committed to a workplace free from psychological harassment, including sexual harassment. This policy applies to everyone who works for the business, including managers, and to customers, suppliers and visitors in their dealings with staff: at the workplace, at work-related activities, and in calls, emails, text messages and social media.
This policy is an integral part of our prevention program or our health and safety action plan.
## What psychological harassment is
Psychological harassment is vexatious behaviour in the form of repeated conduct, words, actions or gestures that are hostile or unwanted, that affect a person''s dignity or psychological or physical integrity, and that make the work environment harmful. A single serious incident can also be harassment if it has a lasting harmful effect.
It includes words, actions or gestures of a sexual nature. Normal management, such as assigning work, evaluating performance or taking reasonable disciplinary measures, is not harassment.
## Conduct of a sexual nature
These behaviours are never tolerated, whoever their author:
- remarks, jokes or insinuations of a sexual nature;
- insistent advances, invitations or requests of a sexual nature;
- looks, gestures or unwanted physical contact of a sexual nature;
- sending or showing messages, pictures or videos of a sexual nature;
- promising a benefit, or threatening a reprisal, in connection with a request of a sexual nature.
## How we prevent harassment
- We identify the risks of harassment, including the risks of conduct of a sexual nature, in our prevention program or action plan: for example working alone or in the evening, contact with customers, conflicts, and what staff tell us.
- We act early: we clarify roles, supervise risky situations and step in at the first inappropriate behaviour.
- We follow up on the measures taken and review this policy at least once a year.
## Information and training
- Everyone receives this policy when hired and each time it changes, and knows where to find it.
- The people designated to receive complaints, and managers, are trained in preventing harassment and handling complaints, including conduct of a sexual nature.
- Staff receive information on what harassment is, how to prevent it and how to report it.
## Work-related social activities
This policy also applies at parties, team meals, outside training and business trips. At these activities:
- respect a refusal the first time it is said;
- drink alcohol in moderation, and do not pressure anyone to drink or to take part;
- if you witness inappropriate behaviour, step in if you can do so safely, and report it.
## Designated persons
Complaints and reports are received and handled by {{report_to_name}}, {{report_to_title}}. If that person is involved in the situation or is not available, contact {{alternate_name}}, {{alternate_title}}.
## How to make a complaint or a report
- Anyone who experiences or witnesses harassment can make a complaint or a report to a designated person, verbally or in writing.
- Give as many details as you can: dates, places, words or gestures, witnesses. You can also hand over documents such as messages, pictures or notes.
- The designated person confirms receipt, explains the next steps and tells you the outcome.
- You can also file a complaint with the CNESST within 2 years of the last incident of harassment. If you are a union member, you can also contact your union.
## Protecting the people involved
- No one will suffer reprisals for making a complaint or a report in good faith, for being a witness or for helping to handle a complaint.
- While a situation is being handled, we take measures to protect the person concerned, for example a temporary change of schedule or work area, without loss of pay.
- A complaint made in bad faith may lead to disciplinary measures.
## Handling a situation
- The designated person meets the person who complained, assesses the situation and takes the protection measures needed.
- If the people concerned agree, the situation can be settled through an informal process, such as a facilitated meeting.
- Otherwise, or if the situation is serious, an impartial person, from inside or outside the business, investigates. Each person concerned is heard and can give their version of the facts.
- The people concerned are told the conclusion. We take the corrective and disciplinary measures that fit the situation, and we follow up.
## Confidentiality
- Complaints, reports, information and documents received are handled confidentially: only the people who need them to handle the situation see them.
- Documents written or obtained while handling a situation are kept confidential and secure for at least 2 years.
## Availability and review
This policy is available to all staff, by posting, online or on paper, and is reviewed at least once a year.
Adopted by {{signed_by_name}}, {{signed_by_title}}, on {{adopted_on}}.',
N'## Politique de prévention et de prise en charge des situations de harcèlement psychologique
{{business_name}} s''engage à offrir un milieu de travail exempt de harcèlement psychologique, y compris le harcèlement sexuel. Cette politique s''applique à toutes les personnes qui travaillent pour l''entreprise, y compris les gestionnaires, ainsi qu''à la clientèle, aux fournisseurs et aux visiteurs dans leurs rapports avec le personnel : sur les lieux de travail, lors des activités liées au travail et dans les appels, les courriels, les textos et les médias sociaux.
Cette politique fait partie intégrante de notre programme de prévention ou de notre plan d''action en santé et en sécurité du travail.
## Qu''est-ce que le harcèlement psychologique
Le harcèlement psychologique est une conduite vexatoire qui se manifeste par des comportements, des paroles, des actes ou des gestes répétés, hostiles ou non désirés, qui portent atteinte à la dignité ou à l''intégrité psychologique ou physique d''une personne et qui rendent son milieu de travail néfaste. Une seule conduite grave peut aussi en être, si elle a un effet nocif continu.
Il comprend les paroles, les actes ou les gestes à caractère sexuel. La gestion normale, comme attribuer le travail, évaluer le rendement ou prendre des mesures disciplinaires raisonnables, n''est pas du harcèlement.
## Conduites à caractère sexuel
Ces comportements ne sont jamais tolérés, peu importe qui en est l''auteur :
- remarques, blagues ou insinuations à caractère sexuel;
- avances, invitations ou demandes insistantes à caractère sexuel;
- regards, gestes ou contacts physiques non désirés à caractère sexuel;
- envoi ou présentation de messages, d''images ou de vidéos à caractère sexuel;
- promesse d''un avantage, ou menace de représailles, liée à une demande à caractère sexuel.
## Comment nous prévenons le harcèlement
- Nous identifions les risques de harcèlement, y compris les risques de conduites à caractère sexuel, dans notre programme de prévention ou notre plan d''action : par exemple le travail seul ou de soir, les contacts avec la clientèle, les conflits et ce que le personnel nous rapporte.
- Nous agissons tôt : nous clarifions les rôles, encadrons les situations à risque et intervenons dès le premier comportement inapproprié.
- Nous faisons le suivi des mesures prises et révisons cette politique au moins une fois par année.
## Information et formation
- Chaque personne reçoit cette politique à l''embauche et chaque fois qu''elle change, et sait où la consulter.
- Les personnes désignées pour recevoir les plaintes, ainsi que les gestionnaires, sont formées à la prévention du harcèlement et à la prise en charge des plaintes, y compris les conduites à caractère sexuel.
- Le personnel reçoit de l''information sur ce qu''est le harcèlement, sur la façon de le prévenir et sur la façon de le signaler.
## Activités sociales liées au travail
Cette politique s''applique aussi lors des fêtes, des repas d''équipe, des formations à l''extérieur et des déplacements. Lors de ces activités :
- respectez un refus dès la première fois qu''il est exprimé;
- consommez l''alcool avec modération et ne poussez personne à boire ni à participer;
- si vous êtes témoin d''un comportement inapproprié, intervenez si vous pouvez le faire sans danger, et signalez-le.
## Personnes désignées
Les plaintes et les signalements sont reçus et pris en charge par {{report_to_name}}, {{report_to_title}}. Si cette personne est visée par la situation ou n''est pas disponible, adressez-vous à {{alternate_name}}, {{alternate_title}}.
## Comment faire une plainte ou un signalement
- Toute personne qui vit du harcèlement ou qui en est témoin peut faire une plainte ou un signalement à une personne désignée, verbalement ou par écrit.
- Donnez le plus de détails possible : dates, lieux, paroles ou gestes, témoins. Vous pouvez aussi remettre des documents, comme des messages, des photos ou des notes.
- La personne désignée confirme la réception, vous explique les prochaines étapes et vous informe de la conclusion.
- Vous pouvez aussi porter plainte à la CNESST dans les 2 ans suivant la dernière manifestation de harcèlement. Si vous êtes membre d''un syndicat, vous pouvez aussi vous adresser à votre syndicat.
## Protection des personnes concernées
- Personne ne subit de représailles pour avoir fait une plainte ou un signalement de bonne foi, pour avoir témoigné ou pour avoir aidé à traiter une plainte.
- Pendant le traitement d''une situation, nous prenons des mesures pour protéger la personne concernée, par exemple un changement temporaire d''horaire ou de lieu de travail, sans perte de salaire.
- Une plainte faite de mauvaise foi peut entraîner des mesures disciplinaires.
## Prise en charge d''une situation
- La personne désignée rencontre la personne qui a porté plainte, évalue la situation et prend les mesures de protection nécessaires.
- Si les personnes concernées y consentent, la situation peut être réglée par une démarche informelle, comme une rencontre facilitée.
- Sinon, ou si la situation est grave, une personne impartiale, de l''entreprise ou de l''extérieur, mène une enquête. Chaque personne concernée est rencontrée et peut donner sa version des faits.
- Les personnes concernées sont informées de la conclusion. Nous prenons les mesures correctives et disciplinaires adaptées à la situation, et nous faisons un suivi.
## Confidentialité
- Les plaintes, les signalements, les renseignements et les documents reçus sont traités de façon confidentielle : seules les personnes qui en ont besoin pour prendre en charge la situation y ont accès.
- Les documents rédigés ou obtenus lors de la prise en charge d''une situation sont conservés de façon confidentielle et sécuritaire pendant au moins 2 ans.
## Accès et révision
Cette politique est accessible à tout le personnel, par affichage, en ligne ou sur papier, et elle est révisée au moins une fois par année.
Adoptée par {{signed_by_name}}, {{signed_by_title}}, le {{adopted_on}}.'),

('prevention_action_plan', '2026.1', '2026-12-12',
N'## Health and Safety Action Plan
{{business_name}} is committed to eliminating at the source the dangers to the health, safety and physical and psychological well-being of its staff. This action plan is prepared with {{liaison_name}}, who acts as the health and safety liaison officer, and with the participation of staff. It is applied without delay and updated at least once a year.
## Risks identified
These risks may affect the health and safety of staff, including psychosocial risks and risks for workers aged 16 or under:
{{risks}}
## Prevention measures, priorities and deadlines
We first try to eliminate a risk at the source, then to replace what is dangerous with something less dangerous, then to use engineering measures, then administrative measures, and only last personal protective equipment.
{{measures}}
## Checking the measures
Each measure is checked by the person responsible, as often as shown:
{{controls}}
## Personal protective equipment
{{ppe}}
The equipment is compliant, suited to the people who wear it, and supplied free of charge.
## Training and information
{{training}}
Staff are told about the risks of their work and the measures to follow, for example at a meeting at the start of a shift.
## Psychological and sexual harassment
Our psychological harassment prevention and complaint processing policy is an integral part of this action plan.
## Updates
This plan is reviewed at least once a year, and sooner when a new risk appears, the work changes or an accident happens. The employer answers the liaison officer''s recommendations within 30 days.
Adopted by {{signed_by_name}}, {{signed_by_title}}, on {{adopted_on}}.',
N'## Plan d''action en santé et en sécurité du travail
{{business_name}} s''engage à éliminer à la source les dangers pour la santé, la sécurité et l''intégrité physique et psychique de son personnel. Ce plan d''action est élaboré avec {{liaison_name}}, qui agit comme agent de liaison en santé et en sécurité, et avec la participation du personnel. Il est appliqué sans délai et mis à jour au moins une fois par année.
## Risques identifiés
Ces risques peuvent affecter la santé et la sécurité du personnel, y compris les risques psychosociaux et les risques pour les personnes de 16 ans ou moins :
{{risks}}
## Mesures de prévention, priorités et échéances
Nous cherchons d''abord à éliminer un risque à la source, puis à remplacer ce qui est dangereux par quelque chose de moins dangereux, puis à appliquer des mesures d''ingénierie, puis des mesures administratives, et seulement en dernier recours des équipements de protection individuelle.
{{measures}}
## Contrôle des mesures
Chaque mesure est vérifiée par la personne responsable, à la fréquence indiquée :
{{controls}}
## Équipements de protection individuelle
{{ppe}}
Les équipements sont conformes, adaptés aux personnes qui les portent et fournis gratuitement.
## Formation et information
{{training}}
Le personnel est informé des risques de son travail et des mesures à suivre, par exemple lors d''une rencontre en début de quart.
## Harcèlement psychologique et sexuel
Notre politique de prévention et de prise en charge des situations de harcèlement psychologique fait partie intégrante de ce plan d''action.
## Mise à jour
Ce plan est révisé au moins une fois par année, et plus tôt lorsqu''un nouveau risque apparaît, que le travail change ou qu''un accident survient. L''employeur répond aux recommandations de l''agent de liaison dans les 30 jours.
Adopté par {{signed_by_name}}, {{signed_by_title}}, le {{adopted_on}}.'),

('prevention_program', '2026.1', '2026-12-12',
N'## Prevention Program
{{business_name}} is committed to eliminating at the source the dangers to the health, safety and physical and psychological well-being of its staff. This prevention program sets out how we identify, correct and control risks, and how prevention is organized. It takes into account the role and the recommendations of the health and safety committee: {{committee}}.
## Risks identified
These risks may affect the health and safety of staff, including psychosocial risks and risks for workers aged 16 or under:
{{risks}}
## Prevention measures, priorities and deadlines
We first try to eliminate a risk at the source, then to replace what is dangerous with something less dangerous, then to use engineering measures, then administrative measures, and only last personal protective equipment.
{{measures}}
## Checking the measures
Each measure is checked by the person responsible, as often as shown: supervision, inspections, maintenance and follow-up.
{{controls}}
## Personal protective equipment
{{ppe}}
The equipment is compliant, suited to the people who wear it, and supplied free of charge.
## Training and information
{{training}}
Staff are told about the risks of their work, the measures and work methods to follow, and the existence of a health and safety policy.
## Health examinations
{{health_exams}}
## Hazardous materials
These hazardous materials are used or kept at the workplace. The list is kept up to date:
{{hazardous_products}}
## First aid
{{first_aid}}
The first-aid service meets the Regulation respecting minimum standards for first aid and first-aid kits: trained first aiders, kits and posted contact information.
## Psychological and sexual harassment
Our psychological harassment prevention and complaint processing policy is an integral part of this prevention program.
## Updates
This program is kept up to date with the health and safety committee, and reviewed at least once a year.
Adopted by {{signed_by_name}}, {{signed_by_title}}, on {{adopted_on}}.',
N'## Programme de prévention
{{business_name}} s''engage à éliminer à la source les dangers pour la santé, la sécurité et l''intégrité physique et psychique de son personnel. Ce programme de prévention présente la façon dont nous identifions, corrigeons et contrôlons les risques, et dont la prévention est organisée. Il tient compte du rôle et des recommandations du comité de santé et de sécurité : {{committee}}.
## Risques identifiés
Ces risques peuvent affecter la santé et la sécurité du personnel, y compris les risques psychosociaux et les risques pour les personnes de 16 ans ou moins :
{{risks}}
## Mesures de prévention, priorités et échéances
Nous cherchons d''abord à éliminer un risque à la source, puis à remplacer ce qui est dangereux par quelque chose de moins dangereux, puis à appliquer des mesures d''ingénierie, puis des mesures administratives, et seulement en dernier recours des équipements de protection individuelle.
{{measures}}
## Contrôle des mesures
Chaque mesure est vérifiée par la personne responsable, à la fréquence indiquée : surveillance, inspections, entretien et suivi.
{{controls}}
## Équipements de protection individuelle
{{ppe}}
Les équipements sont conformes, adaptés aux personnes qui les portent et fournis gratuitement.
## Formation et information
{{training}}
Le personnel est informé des risques de son travail, des mesures et des méthodes de travail à suivre, et de l''existence d''une politique en santé et en sécurité du travail.
## Examens de santé
{{health_exams}}
## Matières dangereuses
Ces matières dangereuses sont utilisées ou entreposées sur les lieux de travail. La liste est tenue à jour :
{{hazardous_products}}
## Premiers secours
{{first_aid}}
Le service de premiers secours respecte le Règlement sur les normes minimales de premiers secours et de premiers soins : secouristes formés, trousses et coordonnées affichées.
## Harcèlement psychologique et sexuel
Notre politique de prévention et de prise en charge des situations de harcèlement psychologique fait partie intégrante de ce programme de prévention.
## Mise à jour
Ce programme est tenu à jour avec le comité de santé et de sécurité et révisé au moins une fois par année.
Adopté par {{signed_by_name}}, {{signed_by_title}}, le {{adopted_on}}.'),
('privacy_policy', '2026.1', '2026-12-13',
N'## Personal Information Protection Policy
{{business_name}} collects and uses personal information about its staff, job applicants and customers. This policy sets out how we protect it, as the Act respecting the protection of personal information in the private sector requires. It applies to everyone who works for the business.
## Person in charge
{{officer_name}}, {{officer_title}}, is in charge of protecting personal information at {{business_name}}. You can reach this person at: {{officer_contact}}. They see that this policy is followed, answer requests and complaints, keep the confidentiality incident register, and assess the privacy risks of new projects that involve personal information.
## Information we collect
{{information_collected}}
## Why we collect it
{{purposes}}
We collect only the information we need for these purposes, and we say why when we collect it. We use and share it only for these purposes, unless the person concerned consents or the law allows it.
## Who can see it
- Only staff who need the information to do their work can see it.
- Paper files are kept locked; computer files are protected by passwords and access rights.
- Service providers who handle information for us sign a written contract that protects it.
## Information outside Québec
{{outside_quebec}}
Before personal information is communicated outside Québec, we assess whether it will be adequately protected there, and the protection is set out in a written agreement.
## How long we keep it
{{retention}}
When we no longer need information, we destroy it securely or anonymize it.
## Your rights
- You can ask to see the personal information we hold about you, and to have it corrected.
- You can ask us to stop distributing your information, or to remove a link to it, in the cases the law provides.
- You can ask for the computerized information you gave us in a structured, commonly used technological format.
- You can withdraw your consent, subject to the law.
Send your request in writing to the person in charge. We answer within 30 days.
## Confidentiality incidents
Anyone who learns that personal information has been lost, or accessed, used or shared without authorization, tells the person in charge right away. We take reasonable measures to reduce the risk of injury and record every incident in our register. If there is a risk of serious injury, we notify the Commission d''accès à l''information and the people concerned promptly.
## Complaints
Send a complaint about how we handle personal information to the person in charge, who answers promptly. If you are not satisfied, you can contact the Commission d''accès à l''information.
## Publication and review
This policy is published on our website, if we have one, in clear and simple terms, and given to staff. It is reviewed at least once a year.
Adopted by {{signed_by_name}}, {{signed_by_title}}, on {{adopted_on}}.',
N'## Politique de protection des renseignements personnels
{{business_name}} recueille et utilise des renseignements personnels sur son personnel, les personnes candidates et sa clientèle. Cette politique explique comment nous les protégeons, comme l''exige la Loi sur la protection des renseignements personnels dans le secteur privé. Elle s''applique à toutes les personnes qui travaillent pour l''entreprise.
## Personne responsable
{{officer_name}}, {{officer_title}}, est la personne responsable de la protection des renseignements personnels de {{business_name}}. Vous pouvez la joindre à : {{officer_contact}}. Elle veille au respect de cette politique, répond aux demandes et aux plaintes, tient le registre des incidents de confidentialité et évalue les facteurs relatifs à la vie privée des nouveaux projets qui touchent des renseignements personnels.
## Renseignements que nous recueillons
{{information_collected}}
## Pourquoi nous les recueillons
{{purposes}}
Nous recueillons seulement les renseignements nécessaires à ces fins, et nous disons pourquoi au moment de les recueillir. Nous les utilisons et les communiquons seulement à ces fins, sauf si la personne concernée y consent ou si la loi le permet.
## Qui peut les consulter
- Seules les personnes qui ont besoin des renseignements pour leur travail peuvent les consulter.
- Les dossiers papier sont gardés sous clé; les dossiers informatiques sont protégés par des mots de passe et des droits d''accès.
- Les fournisseurs qui traitent des renseignements pour nous signent un contrat écrit qui les protège.
## Renseignements à l''extérieur du Québec
{{outside_quebec}}
Avant de communiquer des renseignements personnels à l''extérieur du Québec, nous évaluons s''ils y bénéficieront d''une protection adéquate, et cette protection est prévue dans une entente écrite.
## Combien de temps nous les conservons
{{retention}}
Quand nous n''avons plus besoin des renseignements, nous les détruisons de façon sécuritaire ou les anonymisons.
## Vos droits
- Vous pouvez demander à consulter les renseignements personnels que nous détenons sur vous et à les faire corriger.
- Vous pouvez demander que nous cessions de diffuser vos renseignements, ou que nous désindexions un lien qui y mène, dans les cas prévus par la loi.
- Vous pouvez demander les renseignements informatisés que vous nous avez fournis dans un format technologique structuré et couramment utilisé.
- Vous pouvez retirer votre consentement, sous réserve de la loi.
Envoyez votre demande par écrit à la personne responsable. Nous répondons dans un délai de 30 jours.
## Incidents de confidentialité
Toute personne qui apprend que des renseignements personnels ont été perdus, ou consultés, utilisés ou communiqués sans autorisation, avise immédiatement la personne responsable. Nous prenons les mesures raisonnables pour diminuer le risque de préjudice et notons chaque incident dans notre registre. S''il y a un risque de préjudice sérieux, nous avisons avec diligence la Commission d''accès à l''information et les personnes concernées.
## Plaintes
Adressez toute plainte sur notre façon de traiter les renseignements personnels à la personne responsable, qui y répond avec diligence. Si la réponse ne vous satisfait pas, vous pouvez vous adresser à la Commission d''accès à l''information.
## Publication et révision
Cette politique est publiée sur notre site Web, si nous en avons un, en termes simples et clairs, et remise au personnel. Elle est révisée au moins une fois par année.
Adoptée par {{signed_by_name}}, {{signed_by_title}}, le {{adopted_on}}.')
;

-- Insert-only: a version that exists is never changed.
INSERT INTO [rules].[TemplateVersion] ([TemplateId], [VersionLabel], [PublishedOn], [BodyEn], [BodyFr])
SELECT t.[TemplateId], v.[VersionLabel], v.[PublishedOn], v.[BodyEn], v.[BodyFr]
FROM @QcTemplateVersion v
JOIN [rules].[Template] t ON t.[JurisdictionCode] = 'QC' AND t.[TemplateCode] = v.[Code]
WHERE NOT EXISTS (SELECT 1 FROM [rules].[TemplateVersion] x WHERE x.[TemplateId] = t.[TemplateId] AND x.[VersionLabel] = v.[VersionLabel]);

DECLARE @QcTemplateField TABLE
(
    [Code] VARCHAR(60), [VersionLabel] VARCHAR(20), [FieldCode] VARCHAR(40), [SortOrder] INT,
    [LabelEn] NVARCHAR(200), [LabelFr] NVARCHAR(200), [HintEn] NVARCHAR(300), [HintFr] NVARCHAR(300),
    [IsRequired] BIT, [MaxLength] INT, [DefaultValue] NVARCHAR(200)
);
DECLARE @QcSignedByHintEn NVARCHAR(300) = N'The highest level of management, for example the owner.';
DECLARE @QcSignedByHintFr NVARCHAR(300) = N'La plus haute direction, par exemple la personne propriétaire.';
DECLARE @QcReportToHintEn NVARCHAR(300) = N'Usually the owner or the manager. They must be trained to receive and handle complaints.';
DECLARE @QcReportToHintFr NVARCHAR(300) = N'Habituellement la personne propriétaire ou gestionnaire. Elle doit être formée pour recevoir et prendre en charge les plaintes.';
DECLARE @QcRisksHintEn NVARCHAR(300) = N'One risk a line; start a line with "- " for a bullet. Think of falls, cuts, lifting, machines, chemicals, heat, and psychosocial risks: workload, working alone, aggressive customers.';
DECLARE @QcRisksHintFr NVARCHAR(300) = N'Un risque par ligne; commencez par « - » pour une puce. Pensez aux chutes, coupures, charges, machines, produits chimiques, chaleur, et aux risques psychosociaux : charge de travail, travail seul, clientèle agressive.';
DECLARE @QcMeasuresHintEn NVARCHAR(300) = N'One line a measure: the risk, what you do, the priority and the deadline. For example: - Slippery floor in the kitchen: anti-slip mats, high priority, by March 31.';
DECLARE @QcMeasuresHintFr NVARCHAR(300) = N'Une ligne par mesure : le risque, ce que vous faites, la priorité et l''échéance. Par exemple : - Plancher glissant en cuisine : tapis antidérapants, priorité haute, d''ici le 31 mars.';
DECLARE @QcControlsHintEn NVARCHAR(300) = N'Who checks each measure, and how often. For example: - Fire extinguishers inspected every month: Alex Roy, manager.';
DECLARE @QcControlsHintFr NVARCHAR(300) = N'Qui vérifie chaque mesure, et à quelle fréquence. Par exemple : - Inspection mensuelle des extincteurs : Alex Roy, gérance.';
DECLARE @QcPpeHintEn NVARCHAR(300) = N'For example: - Cut-resistant gloves for the slicer. If none is needed, write: No personal protective equipment is needed for our work.';
DECLARE @QcPpeHintFr NVARCHAR(300) = N'Par exemple : - Gants anti-coupures pour la trancheuse. Si aucun n''est requis, écrivez : Aucun équipement de protection individuelle n''est requis pour notre travail.';
DECLARE @QcTrainingHintEn NVARCHAR(300) = N'The training each job needs and when it is given. For example: - Safe use of the forklift, before first use and every 3 years.';
DECLARE @QcTrainingHintFr NVARCHAR(300) = N'La formation que chaque poste exige et quand elle est donnée. Par exemple : - Utilisation sécuritaire du chariot élévateur, avant la première utilisation et aux 3 ans.';
INSERT INTO @QcTemplateField VALUES
    ('harassment_policy', '2026.1', 'report_to_name',  10, N'Designated person who receives complaints (name)', N'Personne désignée pour recevoir les plaintes (nom)', @QcReportToHintEn, @QcReportToHintFr, 1, 100, NULL),
    ('harassment_policy', '2026.1', 'report_to_title', 20, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),
    ('harassment_policy', '2026.1', 'alternate_name',  30, N'Second designated person, if the first is involved (name)', N'Deuxième personne désignée, si la première est visée (nom)', N'Someone not under the first person''s authority, or an outside person such as your accountant.', N'Une personne qui ne relève pas de la première, ou une personne externe, par exemple votre comptable.', 1, 100, NULL),
    ('harassment_policy', '2026.1', 'alternate_title', 40, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),
    ('harassment_policy', '2026.1', 'signed_by_name',  50, N'Adopted by (name)', N'Adoptée par (nom)', @QcSignedByHintEn, @QcSignedByHintFr, 1, 100, NULL),
    ('harassment_policy', '2026.1', 'signed_by_title', 60, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),

    ('prevention_action_plan', '2026.1', 'liaison_name',    10, N'Health and safety liaison officer (name)', N'Agent de liaison en santé et en sécurité (nom)', N'A worker named by the workers, or by the employer if no one is named.', N'Une personne désignée par le personnel, ou par l''employeur si personne ne l''est.', 1, 100, NULL),
    ('prevention_action_plan', '2026.1', 'risks',           20, N'Risks identified', N'Risques identifiés', @QcRisksHintEn, @QcRisksHintFr, 1, 2000, NULL),
    ('prevention_action_plan', '2026.1', 'measures',        30, N'Prevention measures, priorities and deadlines', N'Mesures de prévention, priorités et échéances', @QcMeasuresHintEn, @QcMeasuresHintFr, 1, 2000, NULL),
    ('prevention_action_plan', '2026.1', 'controls',        40, N'Who checks the measures, and how often', N'Qui vérifie les mesures, et à quelle fréquence', @QcControlsHintEn, @QcControlsHintFr, 1, 1000, NULL),
    ('prevention_action_plan', '2026.1', 'ppe',             50, N'Personal protective equipment', N'Équipements de protection individuelle', @QcPpeHintEn, @QcPpeHintFr, 1, 800, NULL),
    ('prevention_action_plan', '2026.1', 'training',        60, N'Training', N'Formation', @QcTrainingHintEn, @QcTrainingHintFr, 1, 1000, NULL),
    ('prevention_action_plan', '2026.1', 'signed_by_name',  70, N'Adopted by (name)', N'Adopté par (nom)', @QcSignedByHintEn, @QcSignedByHintFr, 1, 100, NULL),
    ('prevention_action_plan', '2026.1', 'signed_by_title', 80, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),

    ('prevention_program', '2026.1', 'committee',          10, N'Health and safety committee and representative', N'Comité de santé et de sécurité et personne représentante', N'Who sits on the committee, and the health and safety representative. For example: Alex Roy (employer), Sam Côté and Dana Lee (workers).', N'Qui siège au comité, et la personne représentante en santé et en sécurité. Par exemple : Alex Roy (employeur), Sam Côté et Dana Lee (personnel).', 1, 300, NULL),
    ('prevention_program', '2026.1', 'risks',              20, N'Risks identified', N'Risques identifiés', @QcRisksHintEn, @QcRisksHintFr, 1, 2000, NULL),
    ('prevention_program', '2026.1', 'measures',           30, N'Prevention measures, priorities and deadlines', N'Mesures de prévention, priorités et échéances', @QcMeasuresHintEn, @QcMeasuresHintFr, 1, 2000, NULL),
    ('prevention_program', '2026.1', 'controls',           40, N'Who checks the measures, and how often', N'Qui vérifie les mesures, et à quelle fréquence', @QcControlsHintEn, @QcControlsHintFr, 1, 1000, NULL),
    ('prevention_program', '2026.1', 'ppe',                50, N'Personal protective equipment', N'Équipements de protection individuelle', @QcPpeHintEn, @QcPpeHintFr, 1, 800, NULL),
    ('prevention_program', '2026.1', 'training',           60, N'Training', N'Formation', @QcTrainingHintEn, @QcTrainingHintFr, 1, 1000, NULL),
    ('prevention_program', '2026.1', 'health_exams',       70, N'Health examinations', N'Examens de santé', N'Pre-employment or periodic exams a regulation requires for your work. If none, write: No health examination is required for our jobs.', N'Les examens avant l''embauche ou en cours d''emploi qu''un règlement exige pour votre travail. Sinon, écrivez : Aucun examen de santé n''est exigé pour nos postes.', 1, 800, NULL),
    ('prevention_program', '2026.1', 'hazardous_products', 80, N'Hazardous materials used or kept', N'Matières dangereuses utilisées ou entreposées', N'One product a line, for example: - Degreaser (cleaning). If none, write: None.', N'Un produit par ligne, par exemple : - Dégraissant (entretien). Sinon, écrivez : Aucune.', 1, 1000, NULL),
    ('prevention_program', '2026.1', 'first_aid',          90, N'First aid: first aiders and kits', N'Premiers secours : secouristes et trousses', N'Who the trained first aiders are, by shift, and where the kits are.', N'Qui sont les secouristes formés, par quart de travail, et où se trouvent les trousses.', 1, 800, NULL),
    ('prevention_program', '2026.1', 'signed_by_name',    100, N'Adopted by (name)', N'Adopté par (nom)', @QcSignedByHintEn, @QcSignedByHintFr, 1, 100, NULL),
    ('prevention_program', '2026.1', 'signed_by_title',   110, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),

    ('privacy_policy', '2026.1', 'officer_name',          10, N'Person in charge of personal information (name)', N'Personne responsable de la protection des renseignements personnels (nom)', N'By default the person with the highest authority, for example the owner. They may delegate the role, in writing, to someone else.', N'Par défaut la personne ayant la plus haute autorité, par exemple la personne propriétaire. Elle peut déléguer cette fonction par écrit à une autre personne.', 1, 100, NULL),
    ('privacy_policy', '2026.1', 'officer_title',         20, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL),
    ('privacy_policy', '2026.1', 'officer_contact',       30, N'How to reach them', N'Comment la joindre', N'An email address or a phone number. It will be published with the policy.', N'Une adresse courriel ou un numéro de téléphone. Il sera publié avec la politique.', 1, 200, NULL),
    ('privacy_policy', '2026.1', 'information_collected', 40, N'Personal information you collect', N'Renseignements personnels que vous recueillez', N'One kind a line, for example: - Staff: name, address, social insurance number, banking details for pay. - Customers: name, phone number, order history.', N'Un type par ligne, par exemple : - Personnel : nom, adresse, numéro d''assurance sociale, coordonnées bancaires pour la paie. - Clientèle : nom, téléphone, historique des commandes.', 1, 1500, NULL),
    ('privacy_policy', '2026.1', 'purposes',              50, N'Why you collect it', N'Pourquoi vous les recueillez', N'One purpose a line, for example: - Paying staff and making government remittances. - Delivering orders and answering customers.', N'Une fin par ligne, par exemple : - Payer le personnel et faire les remises gouvernementales. - Livrer les commandes et répondre à la clientèle.', 1, 1500, NULL),
    ('privacy_policy', '2026.1', 'outside_quebec',        60, N'Information kept or shared outside Québec', N'Renseignements conservés ou communiqués hors du Québec', N'The services that keep information outside Québec, for example payroll, accounting or cloud storage. If none, write: We do not communicate personal information outside Québec.', N'Les services qui conservent des renseignements hors du Québec, par exemple la paie, la comptabilité ou le stockage infonuagique. Sinon, écrivez : Nous ne communiquons aucun renseignement personnel à l''extérieur du Québec.', 1, 1000, NULL),
    ('privacy_policy', '2026.1', 'retention',             70, N'How long you keep it', N'Combien de temps vous les conservez', N'One kind a line, for example: - Payroll records: 6 years after the year they relate to. - Unsuccessful job applications: 1 year.', N'Un type par ligne, par exemple : - Dossiers de paie : 6 ans après l''année visée. - Candidatures non retenues : 1 an.', 1, 1000, NULL),
    ('privacy_policy', '2026.1', 'signed_by_name',        80, N'Adopted by (name)', N'Adoptée par (nom)', @QcSignedByHintEn, @QcSignedByHintFr, 1, 100, NULL),
    ('privacy_policy', '2026.1', 'signed_by_title',       90, N'Their job title', N'Son poste', NULL, NULL, 1, 100, NULL);


INSERT INTO [rules].[TemplateField] ([TemplateVersionId], [FieldCode], [SortOrder], [LabelEn], [LabelFr], [HintEn], [HintFr], [IsRequired], [MaxLength], [DefaultValue])
SELECT v.[TemplateVersionId], f.[FieldCode], f.[SortOrder], f.[LabelEn], f.[LabelFr], f.[HintEn], f.[HintFr], f.[IsRequired], f.[MaxLength], f.[DefaultValue]
FROM @QcTemplateField f
JOIN [rules].[Template] t ON t.[JurisdictionCode] = 'QC' AND t.[TemplateCode] = f.[Code]
JOIN [rules].[TemplateVersion] v ON v.[TemplateId] = t.[TemplateId] AND v.[VersionLabel] = f.[VersionLabel]
WHERE NOT EXISTS (SELECT 1 FROM [rules].[TemplateField] x WHERE x.[TemplateVersionId] = v.[TemplateVersionId] AND x.[FieldCode] = f.[FieldCode]);

-- Answers that are words to translate get an English and a French box. Names stay one box.
DECLARE @QcTranslatable TABLE ([FieldCode] VARCHAR(40) PRIMARY KEY);
INSERT INTO @QcTranslatable VALUES
    ('signed_by_title'), ('report_to_title'), ('alternate_title'),
    ('risks'), ('measures'), ('controls'), ('ppe'), ('training'), ('health_exams'), ('hazardous_products'), ('first_aid'),
    ('officer_title'), ('information_collected'), ('purposes'), ('retention'), ('outside_quebec');

UPDATE f SET [IsTranslatable] = CASE WHEN x.[FieldCode] IS NULL THEN 0 ELSE 1 END
FROM [rules].[TemplateField] f
JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = f.[TemplateVersionId]
JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId] AND t.[JurisdictionCode] = 'QC'
LEFT JOIN @QcTranslatable x ON x.[FieldCode] = f.[FieldCode]
WHERE f.[IsTranslatable] <> CASE WHEN x.[FieldCode] IS NULL THEN 0 ELSE 1 END;
