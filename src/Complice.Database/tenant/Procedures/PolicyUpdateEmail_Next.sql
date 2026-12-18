-- What the policy update notice of one business says (roadmap #72), on a connection for that tenant.
-- Result 1: the business (no row when it is archived): JurisdictionCode, LegalName, PreferredCulture, RemindersEnabled
--           (0 for a test business, roadmap #116: nothing is emailed).
-- Result 2: TemplateVersionId of every version to announce that the business was not checked against yet.
-- Result 3: among those, its policies in force that are on an earlier version of the template: one row per policy,
--           with what changed, how many active employees signed the version in force (Signed) and how many will be
--           asked to sign the new version once it is adopted (ToSign).
-- Result 4: who will be asked to sign, per new version: TemplateVersionId, FullName. The rule of
--           tenant.fn_SignaturesInForce (electronic or on paper): a signature keeps counting only when the text in the language it was read in
--           does not change. That text is the template's body with the same answers, so an employee keeps a
--           signature in force when the new version's body in that language is the same as the adopted one's.
CREATE PROCEDURE [tenant].[PolicyUpdateEmail_Next]
    @TenantId INT,
    @Today    DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Today = COALESCE(@Today, [rules].[fn_Today]());

    SELECT [JurisdictionCode], [LegalName], [PreferredCulture],
           CASE WHEN [IsTest] = 1 THEN CAST(0 AS BIT) ELSE [RemindersEnabled] END AS [RemindersEnabled]
    FROM [tenant].[Tenant]
    WHERE [TenantId] = @TenantId AND [IsArchived] = 0;

    DECLARE @Versions TABLE ([TemplateVersionId] INT PRIMARY KEY, [TemplateId] INT);
    INSERT INTO @Versions
    SELECT v.[TemplateVersionId], v.[TemplateId]
    FROM [rules].[fn_TemplateVersionsToAnnounce](@Today) v
    WHERE NOT EXISTS (SELECT 1 FROM [ops].[PolicyUpdateEmail] p WHERE p.[TenantId] = @TenantId AND p.[TemplateVersionId] = v.[TemplateVersionId]);

    SELECT [TemplateVersionId] FROM @Versions ORDER BY [TemplateVersionId];

    -- The business's policies in force on an earlier version of a template that has a version to announce.
    DECLARE @Affected TABLE ([TemplateVersionId] INT PRIMARY KEY, [TemplateId] INT, [AdoptedPolicyId] INT, [AdoptedVersionId] INT);
    INSERT INTO @Affected
    SELECT x.[TemplateVersionId], x.[TemplateId], f.[AdoptedPolicyId], a.[TemplateVersionId]
    FROM @Versions x
    JOIN [rules].[TemplateVersion] nv ON nv.[TemplateVersionId] = x.[TemplateVersionId]
    JOIN [rules].[Template] t ON t.[TemplateId] = x.[TemplateId]
    JOIN [tenant].[Tenant] tn ON tn.[TenantId] = @TenantId AND tn.[IsArchived] = 0 AND tn.[JurisdictionCode] = t.[JurisdictionCode]
    JOIN [tenant].[fn_PoliciesInForce](@TenantId) f ON f.[TemplateId] = x.[TemplateId]
    JOIN [tenant].[AdoptedPolicy] a ON a.[TenantId] = @TenantId AND a.[AdoptedPolicyId] = f.[AdoptedPolicyId]
    JOIN [rules].[TemplateVersion] av ON av.[TemplateVersionId] = a.[TemplateVersionId]
    WHERE av.[TemplateVersionId] <> nv.[TemplateVersionId] AND av.[PublishedOn] <= nv.[PublishedOn];

    -- Active employees without a signature that will still count after adopting the new version.
    DECLARE @ToSign TABLE ([TemplateVersionId] INT, [EmployeeId] INT, [FullName] NVARCHAR(200));
    INSERT INTO @ToSign
    SELECT x.[TemplateVersionId], e.[EmployeeId], e.[FullName]
    FROM @Affected x
    JOIN [rules].[TemplateVersion] nv ON nv.[TemplateVersionId] = x.[TemplateVersionId]
    JOIN [rules].[TemplateVersion] av ON av.[TemplateVersionId] = x.[AdoptedVersionId]
    JOIN [tenant].[AdoptedPolicy] cur ON cur.[TenantId] = @TenantId AND cur.[AdoptedPolicyId] = x.[AdoptedPolicyId]
    CROSS JOIN [tenant].[Employee] e
    WHERE e.[TenantId] = @TenantId AND e.[IsArchived] = 0
      AND NOT EXISTS (
          SELECT 1
          FROM [tenant].[AdoptedPolicy] signed
          JOIN [rules].[TemplateVersion] sv ON sv.[TemplateVersionId] = signed.[TemplateVersionId] AND sv.[TemplateId] = x.[TemplateId]
          JOIN [tenant].[fn_SignatureEvents](@TenantId) k ON k.[AdoptedPolicyId] = signed.[AdoptedPolicyId] AND k.[EmployeeId] = e.[EmployeeId]
          WHERE signed.[TenantId] = @TenantId
            AND (signed.[AdoptedPolicyId] = cur.[AdoptedPolicyId]
                 OR (k.[Culture] = 'en' AND signed.[ContentHashEn] = cur.[ContentHashEn])
                 OR (k.[Culture] = 'fr' AND signed.[ContentHashFr] = cur.[ContentHashFr]))
            AND ((k.[Culture] = 'en' AND nv.[BodyEn] = av.[BodyEn]) OR (k.[Culture] = 'fr' AND nv.[BodyFr] = av.[BodyFr])));

    SELECT x.[TemplateVersionId], t.[TemplateCode], t.[TitleEn], t.[TitleFr],
           av.[VersionLabel] AS [AdoptedVersionLabel], a.[AdoptedOn],
           nv.[VersionLabel], nv.[PublishedOn], nv.[ChangeSummaryEn], nv.[ChangeSummaryFr],
           (SELECT COUNT(*) FROM [tenant].[fn_SignaturesInForce](@TenantId) k
            JOIN [tenant].[Employee] e ON e.[TenantId] = @TenantId AND e.[EmployeeId] = k.[EmployeeId] AND e.[IsArchived] = 0
            WHERE k.[AdoptedPolicyId] = x.[AdoptedPolicyId]) AS [Signed],
           (SELECT COUNT(*) FROM @ToSign s WHERE s.[TemplateVersionId] = x.[TemplateVersionId]) AS [ToSign]
    FROM @Affected x
    JOIN [rules].[TemplateVersion] nv ON nv.[TemplateVersionId] = x.[TemplateVersionId]
    JOIN [rules].[TemplateVersion] av ON av.[TemplateVersionId] = x.[AdoptedVersionId]
    JOIN [rules].[Template] t ON t.[TemplateId] = x.[TemplateId]
    JOIN [tenant].[AdoptedPolicy] a ON a.[TenantId] = @TenantId AND a.[AdoptedPolicyId] = x.[AdoptedPolicyId]
    ORDER BY t.[SortOrder];

    SELECT [TemplateVersionId], [FullName] FROM @ToSign ORDER BY [TemplateVersionId], [FullName];
END;
