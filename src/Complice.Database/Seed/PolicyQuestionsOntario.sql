-- Ontario quiz questions asked before an employee signs a policy (rules.PolicyQuestion). Safe to run again:
-- the questions are replaced as a whole. Signatures keep the text of the questions and answers they were
-- given (tenant.Acknowledgment.QuizJson), so changing a question here never changes a past record.
DECLARE @Question TABLE
(
    [TemplateCode] VARCHAR(60), [QuestionCode] VARCHAR(40), [SortOrder] INT,
    [PromptEn] NVARCHAR(400), [PromptFr] NVARCHAR(400), [ExplanationEn] NVARCHAR(400), [ExplanationFr] NVARCHAR(400)
);
DECLARE @Choice TABLE
(
    [TemplateCode] VARCHAR(60), [QuestionCode] VARCHAR(40), [ChoiceCode] CHAR(1), [TextEn] NVARCHAR(300), [TextFr] NVARCHAR(300), [IsCorrect] BIT
);

INSERT INTO @Question VALUES
('ohs_policy', 'report_hazard', 10,
    N'You notice a hazard, or you get hurt at work. What does the policy ask you to do?',
    N'Vous remarquez un danger ou vous vous blessez au travail. Que vous demande la politique?',
    N'See "Responsibilities": workers report hazards, injuries and incidents to their supervisor right away.',
    N'Voir « Responsabilités » : le personnel signale immédiatement les dangers, les blessures et les incidents à la personne qui le supervise.'),
('ohs_policy', 'refuse_unsafe', 20,
    N'Which of these is one of your rights under the policy?',
    N'Lequel de ces droits avez-vous selon la politique?',
    N'See "Working together": every worker has the right to refuse work they believe is unsafe.',
    N'Voir « Travailler ensemble » : chaque personne a le droit de refuser un travail qu''elle croit dangereux.'),
('ohs_policy', 'shared', 30,
    N'Who is responsible for health and safety at work?',
    N'Qui est responsable de la santé et de la sécurité au travail?',
    N'See the first paragraph and "Responsibilities": it is a responsibility management, supervisors and workers all share.',
    N'Voir le premier paragraphe et « Responsabilités » : c''est une responsabilité que partagent la direction, les personnes qui supervisent et le personnel.'),

('violence_policy', 'what_is', 10,
    N'A customer threatens to hit you. Is that workplace violence under the policy?',
    N'Une personne de la clientèle menace de vous frapper. Est-ce de la violence au travail selon la politique?',
    N'See "What is workplace violence": a threat of physical force counts, and the policy covers violence by anyone, including customers.',
    N'Voir « Qu''est-ce que la violence au travail » : une menace d''employer une force physique en fait partie, et la politique vise la violence de quiconque, y compris de la clientèle.'),
('violence_policy', 'right_away', 20,
    N'Violence is happening or is about to happen. What should you do?',
    N'De la violence se produit ou est sur le point de se produire. Que devez-vous faire?',
    N'See "Getting help right away": call the emergency number in the policy, alert the person named, and move away from the danger if you can.',
    N'Voir « Obtenir de l''aide immédiatement » : appelez le numéro d''urgence indiqué, prévenez la personne nommée et éloignez-vous du danger si vous le pouvez.'),
('violence_policy', 'how_report', 30,
    N'How can you report an incident, a threat or a concern?',
    N'Comment pouvez-vous signaler un incident, une menace ou une inquiétude?',
    N'See "Reporting": reports can be made verbally or in writing, as soon as possible.',
    N'Voir « Signalement » : le signalement peut se faire verbalement ou par écrit, dès que possible.'),

('harassment_policy', 'alternate', 10,
    N'The person you would normally report to is the one harassing you. What do you do?',
    N'La personne à qui vous signaleriez normalement le harcèlement est celle qui vous harcèle. Que faites-vous?',
    N'See "How to report": in that case, report to the other person the policy names.',
    N'Voir « Comment signaler » : dans ce cas, adressez-vous à l''autre personne nommée dans la politique.'),
('harassment_policy', 'online', 20,
    N'Can harassment happen by text message, email or social media?',
    N'Le harcèlement peut-il se produire par texto, par courriel ou sur les médias sociaux?',
    N'See "What is workplace harassment": it can happen in person or virtually.',
    N'Voir « Qu''est-ce que le harcèlement au travail » : il peut se produire en personne ou virtuellement.'),
('harassment_policy', 'reprisal', 30,
    N'Can you be punished for reporting harassment in good faith?',
    N'Pouvez-vous subir des sanctions pour avoir signalé du harcèlement de bonne foi?',
    N'See "No reprisal": no one will be punished or threatened for reporting in good faith or for taking part in an investigation.',
    N'Voir « Aucunes représailles » : aucune personne ne sera punie ni menacée pour avoir signalé de bonne foi ou participé à une enquête.'),

('disconnect_policy', 'evening_email', 10,
    N'A manager emails you at 9 p.m. on your day off. It is not an emergency. When do you need to answer?',
    N'Une personne gestionnaire vous écrit à 21 h pendant votre journée de congé. Ce n''est pas une urgence. Quand devez-vous répondre?',
    N'See "Outside working hours": a message sent outside working hours does not need an answer before your next working day, unless it is an emergency.',
    N'Voir « En dehors des heures de travail » : un message envoyé en dehors des heures de travail n''a pas à recevoir de réponse avant votre jour de travail suivant, sauf en cas d''urgence.'),
('disconnect_policy', 'when_contact', 20,
    N'When may the business contact you outside your working hours?',
    N'Quand l''entreprise peut-elle communiquer avec vous en dehors de vos heures de travail?',
    N'See "Outside working hours": only in an emergency, or when you are scheduled to be on call.',
    N'Voir « En dehors des heures de travail » : seulement en cas d''urgence ou lorsque vous êtes de garde selon l''horaire.'),

('monitoring_policy', 'what_for', 10,
    N'What does this policy tell you?',
    N'Que vous apprend cette politique?',
    N'See the first paragraph: whether and how the business monitors employees electronically, and how it may use the information.',
    N'Voir le premier paragraphe : si et comment l''entreprise surveille son personnel par voie électronique, et comment elle peut utiliser l''information.'),
('monitoring_policy', 'from_home', 20,
    N'Does the policy apply when you work from home?',
    N'La politique s''applique-t-elle quand vous travaillez de la maison?',
    N'See "Who this policy covers": it applies whether you work at the workplace, from home or both.',
    N'Voir « Personnes visées » : elle s''applique que vous travailliez au lieu de travail, de la maison ou les deux.');

INSERT INTO @Choice VALUES
('ohs_policy', 'report_hazard', 'a', N'Wait for the yearly review of the policy', N'Attendre la révision annuelle de la politique', 0),
('ohs_policy', 'report_hazard', 'b', N'Report it to your supervisor right away', N'Le signaler immédiatement à la personne qui vous supervise', 1),
('ohs_policy', 'report_hazard', 'c', N'Deal with it yourself and tell no one', N'Vous en occuper vous-même sans en parler', 0),
('ohs_policy', 'refuse_unsafe', 'a', N'To refuse work you believe is unsafe', N'Refuser un travail que vous croyez dangereux', 1),
('ohs_policy', 'refuse_unsafe', 'b', N'To skip protective equipment when it slows you down', N'Ne pas porter l''équipement de protection quand il vous ralentit', 0),
('ohs_policy', 'refuse_unsafe', 'c', N'To choose your own working hours', N'Choisir vos propres heures de travail', 0),
('ohs_policy', 'shared', 'a', N'Management only', N'La direction seulement', 0),
('ohs_policy', 'shared', 'b', N'The health and safety representative only', N'La déléguée ou le délégué à la santé et à la sécurité seulement', 0),
('ohs_policy', 'shared', 'c', N'Management, supervisors and workers together', N'La direction, les personnes qui supervisent et le personnel ensemble', 1),

('violence_policy', 'what_is', 'a', N'No, only an actual physical attack counts', N'Non, seule une agression physique réelle compte', 0),
('violence_policy', 'what_is', 'b', N'Yes, a threat of physical force by anyone counts', N'Oui, une menace d''employer une force physique, par quiconque, compte', 1),
('violence_policy', 'what_is', 'c', N'No, the policy only covers co-workers', N'Non, la politique ne vise que les collègues', 0),
('violence_policy', 'right_away', 'a', N'Call the emergency number, alert the person named in the policy and move away from the danger', N'Appeler le numéro d''urgence, prévenir la personne nommée dans la politique et vous éloigner du danger', 1),
('violence_policy', 'right_away', 'b', N'Finish your shift and send an email later', N'Terminer votre quart et envoyer un courriel plus tard', 0),
('violence_policy', 'right_away', 'c', N'Stay and handle it alone', N'Rester et régler la situation vous-même', 0),
('violence_policy', 'how_report', 'a', N'Only in writing, with a witness', N'Seulement par écrit, devant un témoin', 0),
('violence_policy', 'how_report', 'b', N'Only to the police', N'Seulement à la police', 0),
('violence_policy', 'how_report', 'c', N'Verbally or in writing', N'Verbalement ou par écrit', 1),

('harassment_policy', 'alternate', 'a', N'Nothing: you cannot report it', N'Rien : vous ne pouvez pas le signaler', 0),
('harassment_policy', 'alternate', 'b', N'Report to the other person named in the policy', N'Le signaler à l''autre personne nommée dans la politique', 1),
('harassment_policy', 'alternate', 'c', N'Wait until that person leaves the business', N'Attendre que cette personne quitte l''entreprise', 0),
('harassment_policy', 'online', 'a', N'Yes', N'Oui', 1),
('harassment_policy', 'online', 'b', N'No, only in person', N'Non, seulement en personne', 0),
('harassment_policy', 'online', 'c', N'Only during working hours', N'Seulement pendant les heures de travail', 0),
('harassment_policy', 'reprisal', 'a', N'Yes, if the complaint is not proven', N'Oui, si la plainte n''est pas prouvée', 0),
('harassment_policy', 'reprisal', 'b', N'Yes, if the person is a manager', N'Oui, si c''est une personne gestionnaire', 0),
('harassment_policy', 'reprisal', 'c', N'No, reprisals are not allowed', N'Non, les représailles sont interdites', 1),

('disconnect_policy', 'evening_email', 'a', N'Right away', N'Immédiatement', 0),
('disconnect_policy', 'evening_email', 'b', N'On your next working day', N'À votre jour de travail suivant', 1),
('disconnect_policy', 'evening_email', 'c', N'Within the hour', N'Dans l''heure', 0),
('disconnect_policy', 'when_contact', 'a', N'Any time', N'En tout temps', 0),
('disconnect_policy', 'when_contact', 'b', N'In an emergency, or when you are on call', N'En cas d''urgence ou lorsque vous êtes de garde', 1),
('disconnect_policy', 'when_contact', 'c', N'Never, even in an emergency', N'Jamais, même en cas d''urgence', 0),

('monitoring_policy', 'what_for', 'a', N'Your pay schedule', N'Votre calendrier de paie', 0),
('monitoring_policy', 'what_for', 'b', N'Whether and how you are monitored electronically, and how the information may be used', N'Si et comment vous faites l''objet d''une surveillance électronique, et comment l''information peut être utilisée', 1),
('monitoring_policy', 'what_for', 'c', N'How much vacation you get', N'Le nombre de jours de vacances auxquels vous avez droit', 0),
('monitoring_policy', 'from_home', 'a', N'No, only at the workplace', N'Non, seulement au lieu de travail', 0),
('monitoring_policy', 'from_home', 'b', N'Only for managers', N'Seulement pour les personnes gestionnaires', 0),
('monitoring_policy', 'from_home', 'c', N'Yes', N'Oui', 1);

-- Every question has exactly one correct answer.
IF EXISTS (SELECT 1 FROM @Question q
           WHERE (SELECT COUNT(*) FROM @Choice c WHERE c.[TemplateCode] = q.[TemplateCode] AND c.[QuestionCode] = q.[QuestionCode] AND c.[IsCorrect] = 1) <> 1)
    THROW 50000, N'Each quiz question needs exactly one correct answer.', 1;

DELETE FROM [rules].[PolicyQuestion] WHERE [JurisdictionCode] = 'ON';  -- choices go with them (cascade)

INSERT INTO [rules].[PolicyQuestion] ([JurisdictionCode], [TemplateCode], [QuestionCode], [SortOrder], [PromptEn], [PromptFr], [ExplanationEn], [ExplanationFr])
SELECT 'ON', [TemplateCode], [QuestionCode], [SortOrder], [PromptEn], [PromptFr], [ExplanationEn], [ExplanationFr] FROM @Question;

INSERT INTO [rules].[PolicyQuestionChoice] ([JurisdictionCode], [TemplateCode], [QuestionCode], [ChoiceCode], [TextEn], [TextFr], [IsCorrect])
SELECT 'ON', [TemplateCode], [QuestionCode], [ChoiceCode], [TextEn], [TextFr], [IsCorrect] FROM @Choice;
