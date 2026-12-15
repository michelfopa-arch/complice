-- A business's key people (roadmap #87), one row per role saved, "same as the signer" filled in (tenant.fn_KeyPeople).
-- When the business has not saved any yet: suggestions from its latest adoptions instead, flagged IsSuggestion = 1:
-- for each role, the name, position and contact typed in the latest adopted policy that names that role
-- (rules.TemplateField.KeyPersonRole). An answer saved before the two language boxes existed counts for both
-- languages. Nothing is written.
CREATE PROCEDURE [tenant].[KeyPeople_Get]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM [tenant].[KeyPerson] WHERE [TenantId] = @TenantId)
    BEGIN
        SELECT [RoleCode], [SameAsRole], [FullName], [PositionCode], [PositionEn], [PositionFr], [Contact], [UpdatedUtc],
               CAST(0 AS BIT) AS [IsSuggestion]
        FROM [tenant].[fn_KeyPeople](@TenantId);
        RETURN;
    END;

    WITH [answers] AS
    (
        SELECT f.[KeyPersonRole] AS [RoleCode], f.[KeyPersonPart] AS [Part], a.[AdoptedPolicyId],
               NULLIF(LTRIM(RTRIM(JSON_VALUE(a.[ValuesJson], N'$."' + f.[FieldCode] + N'"'))), N'') AS [Plain],
               NULLIF(LTRIM(RTRIM(JSON_VALUE(a.[ValuesJson], N'$."' + f.[FieldCode] + N':en"'))), N'') AS [En],
               NULLIF(LTRIM(RTRIM(JSON_VALUE(a.[ValuesJson], N'$."' + f.[FieldCode] + N':fr"'))), N'') AS [Fr]
        FROM [tenant].[AdoptedPolicy] a
        JOIN [rules].[TemplateField] f ON f.[TemplateVersionId] = a.[TemplateVersionId]
        WHERE a.[TenantId] = @TenantId AND f.[KeyPersonRole] IS NOT NULL
    ),
    [latest] AS
    (
        SELECT [RoleCode], MAX([AdoptedPolicyId]) AS [AdoptedPolicyId]
        FROM [answers]
        WHERE [Part] = 'name' AND COALESCE([Plain], [En], [Fr]) IS NOT NULL
        GROUP BY [RoleCode]
    )
    SELECT l.[RoleCode], CAST(NULL AS VARCHAR(20)) AS [SameAsRole],
           (SELECT TOP (1) COALESCE(x.[Plain], x.[En], x.[Fr]) FROM [answers] x
            WHERE x.[RoleCode] = l.[RoleCode] AND x.[AdoptedPolicyId] = l.[AdoptedPolicyId] AND x.[Part] = 'name') AS [FullName],
           CAST(NULL AS VARCHAR(40)) AS [PositionCode],
           (SELECT TOP (1) COALESCE(x.[En], CASE WHEN x.[Fr] IS NULL THEN x.[Plain] END) FROM [answers] x
            WHERE x.[RoleCode] = l.[RoleCode] AND x.[AdoptedPolicyId] = l.[AdoptedPolicyId] AND x.[Part] = 'position') AS [PositionEn],
           (SELECT TOP (1) COALESCE(x.[Fr], CASE WHEN x.[En] IS NULL THEN x.[Plain] END) FROM [answers] x
            WHERE x.[RoleCode] = l.[RoleCode] AND x.[AdoptedPolicyId] = l.[AdoptedPolicyId] AND x.[Part] = 'position') AS [PositionFr],
           (SELECT TOP (1) COALESCE(x.[Plain], x.[En], x.[Fr]) FROM [answers] x
            WHERE x.[RoleCode] = l.[RoleCode] AND x.[AdoptedPolicyId] = l.[AdoptedPolicyId] AND x.[Part] = 'contact') AS [Contact],
           CAST(NULL AS DATETIME2(0)) AS [UpdatedUtc],
           CAST(1 AS BIT) AS [IsSuggestion]
    FROM [latest] l;
END;
