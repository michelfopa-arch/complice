-- The rules engine: obligations in force on @AsOf whose conditions all match the answers.
-- @AnswersJson: [{"q":"headcount","o":"n25_49"}, ...].
-- AD-16: nothing applies unless all employees work in the jurisdiction (all_in_province = yes).
-- Used for saved answers (Obligation_EvaluateForTenant) and unsaved ones (Obligation_EvaluateForAnswers).
CREATE FUNCTION [rules].[fn_ObligationsForAnswers]
(
    @JurisdictionCode CHAR(2),
    @AsOf             DATE,
    @AnswersJson      NVARCHAR(MAX)
)
RETURNS TABLE
AS
RETURN
    WITH [Answer] AS
    (
        SELECT [q] AS [QuestionCode], [o] AS [OptionCode]
        FROM OPENJSON(@AnswersJson) WITH ([q] VARCHAR(40) '$.q', [o] VARCHAR(40) '$.o')
    )
    SELECT ob.[ObligationId]
    FROM [rules].[Obligation] ob
    WHERE ob.[JurisdictionCode] = @JurisdictionCode
      AND ob.[EffectiveFrom] <= @AsOf
      AND (ob.[EffectiveTo] IS NULL OR ob.[EffectiveTo] > @AsOf)
      AND EXISTS (SELECT 1 FROM [Answer] a WHERE a.[QuestionCode] = 'all_in_province' AND a.[OptionCode] = 'yes')
      -- No question named by the conditions is left without a matching answer.
      AND NOT EXISTS
      (
          SELECT 1
          FROM [rules].[ObligationCondition] c
          WHERE c.[ObligationId] = ob.[ObligationId]
            AND NOT EXISTS
            (
                SELECT 1
                FROM [rules].[ObligationCondition] allowed
                JOIN [Answer] a ON a.[QuestionCode] = allowed.[QuestionCode] AND a.[OptionCode] = allowed.[OptionCode]
                WHERE allowed.[ObligationId] = ob.[ObligationId] AND allowed.[QuestionCode] = c.[QuestionCode]
            )
      );
