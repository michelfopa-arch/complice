-- The templates of the business's jurisdiction, whether each is required by an obligation that
-- applies to the business, and the latest adoption (if any) compared with the current version.
-- NextVersionLabel/NextPublishedOn: the next version, when one is announced for a later date.
-- AdoptedPublishedOn, CurrentChangeSummaryEn/Fr: the date of the version in force, and what the current version
-- changed (roadmap #72: each adopted policy shows its version; a newer one says what changed).
-- BoughtUpdatesUntil: bought once (roadmap #23), new versions included until then. CanAdopt: adopting the current
-- version now passes the plan check of tenant.Policy_Adopt (always on a paid plan or the trial).
-- NamesChanged (roadmap #87): key people were saved after the policy in force was adopted, and one of them is not
-- what the policy says (a name, a position in a language, the privacy officer's contact). Nothing is re-adopted.
-- CoveredByOwnPolicyId, CoveredByTitleEn/Fr (round 7): the owner said one of their own policies in force (not removed)
-- meets this template's obligation (tenant.OwnPolicy.ObligationCode); the oldest such one. Only the owner's own
-- choice: an own policy without an obligation never covers anything, and nothing is checked in its text.
CREATE PROCEDURE [tenant].[Policy_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today DATE = [rules].[fn_Today]();
    DECLARE @JurisdictionCode CHAR(2) =
        (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [IsArchived] = 0);
    IF @JurisdictionCode IS NULL
        THROW 50024, N'TENANT_NOT_FOUND', 1;

    DECLARE @AnswersJson NVARCHAR(MAX) =
        (SELECT [QuestionCode] AS [q], [OptionCode] AS [o] FROM [tenant].[TenantProfileAnswer] WHERE [TenantId] = @TenantId FOR JSON PATH);
    DECLARE @IsFree BIT = CASE WHEN EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free') THEN 1 ELSE 0 END;

    SELECT t.[TemplateCode], t.[ObligationCode], t.[TitleEn], t.[TitleFr],
           cv.[TemplateVersionId] AS [CurrentVersionId], current_version.[VersionLabel] AS [CurrentVersionLabel],
           current_version.[PublishedOn] AS [CurrentPublishedOn],
           current_version.[ChangeSummaryEn] AS [CurrentChangeSummaryEn], current_version.[ChangeSummaryFr] AS [CurrentChangeSummaryFr],
           next_version.[VersionLabel] AS [NextVersionLabel], next_version.[PublishedOn] AS [NextPublishedOn],
           CAST(CASE WHEN EXISTS (SELECT 1
                                  FROM [rules].[fn_ObligationsForAnswers](@JurisdictionCode, @Today, @AnswersJson) f
                                  JOIN [rules].[Obligation] o ON o.[ObligationId] = f.[ObligationId]
                                  WHERE o.[ObligationCode] = t.[ObligationCode]) THEN 1 ELSE 0 END AS BIT) AS [IsRequired],
           latest.[AdoptedPolicyId], latest.[AdoptedOn], adopted_version.[VersionLabel] AS [AdoptedVersionLabel],
           adopted_version.[PublishedOn] AS [AdoptedPublishedOn],
           CAST(CASE WHEN latest.[TemplateVersionId] <> cv.[TemplateVersionId] THEN 1 ELSE 0 END AS BIT) AS [IsOutdated],
           bought.[UpdatesUntil] AS [BoughtUpdatesUntil],
           CAST(CASE WHEN @IsFree = 0 THEN 1
                     WHEN current_version.[PublishedOn] <= CAST(bought.[UpdatesUntil] AS DATE) THEN 1
                     WHEN NOT EXISTS (SELECT 1 FROM [tenant].[fn_PoliciesInForce](@TenantId) p
                                      WHERE p.[TemplateId] <> t.[TemplateId]
                                        AND NOT EXISTS (SELECT 1 FROM [billing].[fn_PolicyBought](@TenantId, p.[TemplateId]) b WHERE b.[UpdatesUntil] IS NOT NULL)) THEN 1
                     ELSE 0 END AS BIT) AS [CanAdopt],
           CAST(CASE WHEN EXISTS
               (SELECT 1
                FROM [rules].[TemplateField] f
                JOIN [tenant].[fn_KeyPeople](@TenantId) kp ON kp.[RoleCode] = f.[KeyPersonRole]
                CROSS APPLY (VALUES
                    ('en', CASE f.[KeyPersonPart] WHEN 'name' THEN kp.[FullName] WHEN 'position' THEN kp.[PositionEn] ELSE kp.[Contact] END),
                    ('fr', CASE f.[KeyPersonPart] WHEN 'name' THEN kp.[FullName] WHEN 'position' THEN kp.[PositionFr] ELSE kp.[Contact] END)) want ([Language], [Value])
                WHERE f.[TemplateVersionId] = latest.[TemplateVersionId] AND kp.[UpdatedUtc] > latest.[AdoptedUtc]
                  AND want.[Value] IS NOT NULL
                  AND want.[Value] <> COALESCE(
                        NULLIF(JSON_VALUE(latest.[ValuesJson], N'$."' + f.[FieldCode] + N':' + want.[Language] + N'"'), N''),
                        JSON_VALUE(latest.[ValuesJson], N'$."' + f.[FieldCode] + N'"'), N''))
               THEN 1 ELSE 0 END AS BIT) AS [NamesChanged],
           covered.[OwnPolicyId] AS [CoveredByOwnPolicyId], covered.[TitleEn] AS [CoveredByTitleEn], covered.[TitleFr] AS [CoveredByTitleFr]
    FROM [rules].[Template] t
    JOIN [rules].[fn_CurrentTemplateVersion](@Today) cv ON cv.[TemplateId] = t.[TemplateId]
    JOIN [rules].[TemplateVersion] current_version ON current_version.[TemplateVersionId] = cv.[TemplateVersionId]
    OUTER APPLY
    (
        SELECT TOP (1) a.[AdoptedPolicyId], a.[AdoptedOn], a.[TemplateVersionId], a.[AdoptedUtc], a.[ValuesJson]
        FROM [tenant].[AdoptedPolicy] a
        JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = a.[TemplateVersionId]
        WHERE a.[TenantId] = @TenantId AND v.[TemplateId] = t.[TemplateId]
        ORDER BY a.[AdoptedPolicyId] DESC
    ) latest
    OUTER APPLY
    (
        SELECT TOP (1) n.[VersionLabel], n.[PublishedOn]
        FROM [rules].[TemplateVersion] n
        WHERE n.[TemplateId] = t.[TemplateId] AND n.[PublishedOn] > @Today
        ORDER BY n.[PublishedOn], n.[TemplateVersionId]
    ) next_version
    OUTER APPLY
    (
        SELECT TOP (1) o.[OwnPolicyId], a.[TitleEn], a.[TitleFr]
        FROM [tenant].[fn_PoliciesInForce](@TenantId) f
        JOIN [tenant].[OwnPolicy] o ON o.[TenantId] = @TenantId AND o.[OwnPolicyId] = f.[OwnPolicyId]
        JOIN [tenant].[AdoptedPolicy] a ON a.[TenantId] = @TenantId AND a.[AdoptedPolicyId] = f.[AdoptedPolicyId]
        WHERE o.[ObligationCode] = t.[ObligationCode] AND o.[RemovedUtc] IS NULL
        ORDER BY o.[OwnPolicyId]
    ) covered
    CROSS APPLY [billing].[fn_PolicyBought](@TenantId, t.[TemplateId]) bought
    LEFT JOIN [rules].[TemplateVersion] adopted_version ON adopted_version.[TemplateVersionId] = latest.[TemplateVersionId]
    WHERE t.[JurisdictionCode] = @JurisdictionCode
    ORDER BY t.[SortOrder];
END;
