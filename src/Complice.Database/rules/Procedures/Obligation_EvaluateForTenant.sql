-- Obligations that apply to a business on @AsOf (default today), from its saved setup answers,
-- with the status of each from the latest evidence:
--   missing     nothing recorded, or last marked not done
--   done        marked done, and not yet due for review
--   review_due  marked done, but ReviewMonths have passed since the date it was done
--   changed     marked done under an older version of the rule (AD-6): check it again
-- Result 1: obligations. Result 2: their sources. Reads tenant rows, so Row-Level Security applies.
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
               WHEN ob.[ReviewMonths] IS NOT NULL AND DATEADD(MONTH, ob.[ReviewMonths], e.[CompletedOn]) <= @AsOf THEN 'review_due'
               ELSE 'done'
           END AS [Status],
           CASE WHEN e.[IsDone] = 1 THEN e.[CompletedOn] END AS [CompletedOn],
           CASE WHEN e.[IsDone] = 1 AND ob.[ReviewMonths] IS NOT NULL
                THEN DATEADD(MONTH, ob.[ReviewMonths], e.[CompletedOn]) END AS [NextReviewOn]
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
    ORDER BY ob.[SortOrder];

    SELECT s.[ObligationId], s.[SortOrder], s.[TitleEn], s.[TitleFr], s.[UrlEn], s.[UrlFr]
    FROM @Applicable a
    JOIN [rules].[ObligationSource] s ON s.[ObligationId] = a.[ObligationId]
    ORDER BY s.[ObligationId], s.[SortOrder];
END;
