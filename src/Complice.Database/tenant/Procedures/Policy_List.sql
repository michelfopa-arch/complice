-- The templates of the business's jurisdiction, whether each is required by an obligation that
-- applies to the business, and the latest adoption (if any) compared with the current version.
-- NextVersionLabel/NextPublishedOn: the next version, when one is announced for a later date.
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

    SELECT t.[TemplateCode], t.[ObligationCode], t.[TitleEn], t.[TitleFr],
           cv.[TemplateVersionId] AS [CurrentVersionId], current_version.[VersionLabel] AS [CurrentVersionLabel],
           current_version.[PublishedOn] AS [CurrentPublishedOn],
           next_version.[VersionLabel] AS [NextVersionLabel], next_version.[PublishedOn] AS [NextPublishedOn],
           CAST(CASE WHEN EXISTS (SELECT 1
                                  FROM [rules].[fn_ObligationsForAnswers](@JurisdictionCode, @Today, @AnswersJson) f
                                  JOIN [rules].[Obligation] o ON o.[ObligationId] = f.[ObligationId]
                                  WHERE o.[ObligationCode] = t.[ObligationCode]) THEN 1 ELSE 0 END AS BIT) AS [IsRequired],
           latest.[AdoptedPolicyId], latest.[AdoptedOn], adopted_version.[VersionLabel] AS [AdoptedVersionLabel],
           CAST(CASE WHEN latest.[TemplateVersionId] <> cv.[TemplateVersionId] THEN 1 ELSE 0 END AS BIT) AS [IsOutdated]
    FROM [rules].[Template] t
    JOIN [rules].[fn_CurrentTemplateVersion](@Today) cv ON cv.[TemplateId] = t.[TemplateId]
    JOIN [rules].[TemplateVersion] current_version ON current_version.[TemplateVersionId] = cv.[TemplateVersionId]
    OUTER APPLY
    (
        SELECT TOP (1) a.[AdoptedPolicyId], a.[AdoptedOn], a.[TemplateVersionId]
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
    LEFT JOIN [rules].[TemplateVersion] adopted_version ON adopted_version.[TemplateVersionId] = latest.[TemplateVersionId]
    WHERE t.[JurisdictionCode] = @JurisdictionCode
    ORDER BY t.[SortOrder];
END;
