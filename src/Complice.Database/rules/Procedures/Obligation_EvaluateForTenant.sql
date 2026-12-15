-- Obligations that apply to a business on @AsOf (default today), from its saved setup answers,
-- with the status of each from the latest evidence:
--   missing     nothing recorded, or last marked not done
--   done        marked done, and not yet due for review
--   review_due  marked done, but its next date has come: ReviewMonths after the date it was done, or the
--               rule's DueOn when the work was done more than a year before that deadline
--   changed     marked done under an older version of the rule (AD-6): check it again
-- DueOn: for an obligation not done yet, the rule's deadline, if it has one.
-- Result 1: obligations. Result 2: their sources. Result 3: why each one appears (roadmap #94): the saved answers that
-- match its conditions, with the question and answer texts; without a row it may apply to every employer.
-- Reads tenant rows, so Row-Level Security applies.
CREATE PROCEDURE [rules].[Obligation_EvaluateForTenant]
    @TenantId INT,
    @AsOf     DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @AsOf = COALESCE(@AsOf, [rules].[fn_Today]());

    DECLARE @JurisdictionCode CHAR(2) =
        (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [IsArchived] = 0);
    IF @JurisdictionCode IS NULL
        THROW 50024, N'TENANT_NOT_FOUND', 1;

    DECLARE @AnswersJson NVARCHAR(MAX) =
        (SELECT [QuestionCode] AS [q], [OptionCode] AS [o]
         FROM [tenant].[TenantProfileAnswer]
         WHERE [TenantId] = @TenantId
         FOR JSON PATH);

    DECLARE @Applicable TABLE ([ObligationId] INT PRIMARY KEY);
    INSERT INTO @Applicable SELECT [ObligationId] FROM [rules].[fn_ObligationsForAnswers](@JurisdictionCode, @AsOf, @AnswersJson);

    SELECT ob.[ObligationId], ob.[ObligationCode], ob.[Category], ob.[ReviewMonths],
           ob.[TitleEn], ob.[TitleFr], ob.[SummaryEn], ob.[SummaryFr],
           CASE
               WHEN e.[IsDone] IS NULL OR e.[IsDone] = 0 THEN 'missing'
               WHEN e.[ObligationId] <> ob.[ObligationId] THEN 'changed'
               WHEN n.[NextReviewOn] <= @AsOf THEN 'review_due'
               ELSE 'done'
           END AS [Status],
           CASE WHEN e.[IsDone] = 1 THEN e.[CompletedOn] END AS [CompletedOn],
           n.[NextReviewOn],
           CASE WHEN e.[IsDone] IS NULL OR e.[IsDone] = 0 THEN ob.[DueOn] END AS [DueOn]
    FROM @Applicable a
    JOIN [rules].[Obligation] ob ON ob.[ObligationId] = a.[ObligationId]
    OUTER APPLY
    (
        SELECT TOP (1) ev.[ObligationId], ev.[IsDone], ev.[CompletedOn]
        FROM [tenant].[ObligationEvidence] ev
        JOIN [rules].[Obligation] version ON version.[ObligationId] = ev.[ObligationId]
        WHERE ev.[TenantId] = @TenantId
          AND version.[JurisdictionCode] = ob.[JurisdictionCode]
          AND version.[ObligationCode] = ob.[ObligationCode]
        ORDER BY ev.[EvidenceId] DESC
    ) e
    CROSS APPLY
    (
        SELECT CASE WHEN e.[IsDone] = 1 THEN DATEADD(MONTH, ob.[ReviewMonths], e.[CompletedOn]) END AS [ByReview],
               -- Done more than a year before the deadline: that work was for an earlier one.
               CASE WHEN e.[IsDone] = 1 AND e.[CompletedOn] <= DATEADD(YEAR, -1, ob.[DueOn]) THEN ob.[DueOn] END AS [ByDeadline]
    ) d
    CROSS APPLY
    (
        SELECT CASE WHEN d.[ByDeadline] IS NOT NULL AND (d.[ByReview] IS NULL OR d.[ByDeadline] < d.[ByReview])
                    THEN d.[ByDeadline] ELSE d.[ByReview] END AS [NextReviewOn]
    ) n
    ORDER BY ob.[SortOrder];

    SELECT s.[ObligationId], s.[SortOrder], s.[TitleEn], s.[TitleFr], s.[UrlEn], s.[UrlFr]
    FROM @Applicable a
    JOIN [rules].[ObligationSource] s ON s.[ObligationId] = a.[ObligationId]
    ORDER BY s.[ObligationId], s.[SortOrder];

    SELECT c.[ObligationId], c.[QuestionCode], q.[SortOrder] AS [QuestionOrder], q.[TextEn] AS [QuestionEn], q.[TextFr] AS [QuestionFr],
           c.[OptionCode], o.[SortOrder] AS [OptionOrder], o.[LabelEn] AS [OptionEn], o.[LabelFr] AS [OptionFr]
    FROM @Applicable a
    JOIN [rules].[ObligationCondition] c ON c.[ObligationId] = a.[ObligationId]
    JOIN [tenant].[TenantProfileAnswer] ans
        ON ans.[TenantId] = @TenantId AND ans.[QuestionCode] = c.[QuestionCode] AND ans.[OptionCode] = c.[OptionCode]
    JOIN [rules].[ProfileQuestion] q ON q.[JurisdictionCode] = c.[JurisdictionCode] AND q.[QuestionCode] = c.[QuestionCode]
    JOIN [rules].[ProfileOption] o
        ON o.[JurisdictionCode] = c.[JurisdictionCode] AND o.[QuestionCode] = c.[QuestionCode] AND o.[OptionCode] = c.[OptionCode]
    ORDER BY c.[ObligationId], q.[SortOrder];
END;
