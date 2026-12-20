-- Québec quiz questions asked before an employee signs a policy (rules.PolicyQuestion, roadmap #29). Safe to run
-- again: the Québec questions are replaced as a whole. Signatures keep the questions and answers they were given.
-- Variables are prefixed Qc so they never clash with the Ontario file in the same batch.
DECLARE @QcQuestion TABLE
(
    [TemplateCode] VARCHAR(60), [QuestionCode] VARCHAR(40), [SortOrder] INT,
    [PromptEn] NVARCHAR(400), [PromptFr] NVARCHAR(400), [ExplanationEn] NVARCHAR(400), [ExplanationFr] NVARCHAR(400)
);
DECLARE @QcChoice TABLE
(
    [TemplateCode] VARCHAR(60), [QuestionCode] VARCHAR(40), [ChoiceCode] CHAR(1), [TextEn] NVARCHAR(300), [TextFr] NVARCHAR(300), [IsCorrect] BIT
);

INSERT INTO @QcQuestion VALUES
('harassment_policy', 'alternate', 10,
    N'The designated person who receives complaints is involved in the situation. What do you do?',
    N'La personne désignée pour recevoir les plaintes est visée par la situation. Que faites-vous?',
    N'See "Designated persons" and "Complaint to the CNESST": contact the second designated person if the policy names one. You can also file a complaint with the CNESST.',
    N'Voir « Personnes désignées » et « Recours à la CNESST » : adressez-vous à la deuxième personne désignée si la politique en nomme une. Vous pouvez aussi porter plainte à la CNESST.'),
('harassment_policy', 'social', 20,
    N'Does the policy apply at the team''s holiday party?',
    N'La politique s''applique-t-elle au party des Fêtes de l''équipe?',
    N'See "Work-related social activities": it applies at parties, team meals, outside training and business trips.',
    N'Voir « Activités sociales liées au travail » : elle s''applique aux fêtes, aux repas d''équipe, aux formations à l''extérieur et aux déplacements.'),
('harassment_policy', 'sexual', 30,
    N'A coworker keeps sending you jokes of a sexual nature by text message. Is that covered by the policy?',
    N'Une ou un collègue vous envoie sans cesse des blagues à caractère sexuel par texto. Est-ce visé par la politique?',
    N'See "Appendix 1 – Recognizing psychological or sexual harassment": jokes and messages of a sexual nature are never tolerated, including by text message.',
    N'Voir « Annexe 1 – Reconnaître le harcèlement psychologique ou sexuel » : les blagues et les messages à caractère sexuel ne sont jamais tolérés, y compris par texto.'),
('harassment_policy', 'reprisal', 40,
    N'Can you be punished for making a complaint in good faith?',
    N'Pouvez-vous subir une sanction pour avoir fait une plainte de bonne foi?',
    N'See "Our commitments when a situation is reported": no one suffers reprisals for a complaint or a report made in good faith.',
    N'Voir « Nos engagements quand une situation nous est signalée » : personne ne subit de représailles pour une plainte ou un signalement fait de bonne foi.');

INSERT INTO @QcChoice VALUES
('harassment_policy', 'alternate', 'a', N'Say nothing', N'Ne rien dire', 0),
('harassment_policy', 'alternate', 'b', N'Contact the second designated person named in the policy, or file a complaint with the CNESST', N'S''adresser à la deuxième personne désignée nommée dans la politique, ou porter plainte à la CNESST', 1),
('harassment_policy', 'alternate', 'c', N'Wait for the yearly review of the policy', N'Attendre la révision annuelle de la politique', 0),
('harassment_policy', 'social', 'a', N'No, only during working hours', N'Non, seulement pendant les heures de travail', 0),
('harassment_policy', 'social', 'b', N'Only if alcohol is served', N'Seulement si de l''alcool est servi', 0),
('harassment_policy', 'social', 'c', N'Yes', N'Oui', 1),
('harassment_policy', 'sexual', 'a', N'Yes', N'Oui', 1),
('harassment_policy', 'sexual', 'b', N'No, it happens outside work', N'Non, cela se passe en dehors du travail', 0),
('harassment_policy', 'sexual', 'c', N'Only if a manager sends them', N'Seulement si c''est une personne gestionnaire', 0),
('harassment_policy', 'reprisal', 'a', N'No', N'Non', 1),
('harassment_policy', 'reprisal', 'b', N'Yes, if the complaint is not proven', N'Oui, si la plainte n''est pas prouvée', 0),
('harassment_policy', 'reprisal', 'c', N'Yes, if it concerns a manager', N'Oui, si elle vise une personne gestionnaire', 0);

-- Every question has exactly one correct answer.
IF EXISTS (SELECT 1 FROM @QcQuestion q
           WHERE (SELECT COUNT(*) FROM @QcChoice c WHERE c.[TemplateCode] = q.[TemplateCode] AND c.[QuestionCode] = q.[QuestionCode] AND c.[IsCorrect] = 1) <> 1)
    THROW 50000, N'Each Québec quiz question needs exactly one correct answer.', 1;

DELETE FROM [rules].[PolicyQuestion] WHERE [JurisdictionCode] = 'QC';  -- choices go with them (cascade)

INSERT INTO [rules].[PolicyQuestion] ([JurisdictionCode], [TemplateCode], [QuestionCode], [SortOrder], [PromptEn], [PromptFr], [ExplanationEn], [ExplanationFr])
SELECT 'QC', [TemplateCode], [QuestionCode], [SortOrder], [PromptEn], [PromptFr], [ExplanationEn], [ExplanationFr] FROM @QcQuestion;

INSERT INTO [rules].[PolicyQuestionChoice] ([JurisdictionCode], [TemplateCode], [QuestionCode], [ChoiceCode], [TextEn], [TextFr], [IsCorrect])
SELECT 'QC', [TemplateCode], [QuestionCode], [ChoiceCode], [TextEn], [TextFr], [IsCorrect] FROM @QcChoice;
