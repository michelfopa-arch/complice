-- The policy in force for a template: the business's latest adoption. No row if never adopted.
-- @TemplateCode "own-{OwnPolicyId}" names one of the business's own policies (roadmap #40): its latest adoption,
-- with its text (or its PDF file, roadmap #109) and the review the owner chose (roadmap #108), while it is not removed.
CREATE PROCEDURE [tenant].[AdoptedPolicy_GetLatest]
    @TenantId     INT,
    @TemplateCode VARCHAR(60)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OwnPolicyId INT = CASE WHEN @TemplateCode LIKE 'own-%' THEN TRY_CAST(SUBSTRING(@TemplateCode, 5, 20) AS INT) END;

    IF @OwnPolicyId IS NOT NULL
    BEGIN
        SELECT TOP (1) a.[AdoptedPolicyId], a.[TemplateVersionId], a.[ValuesJson], a.[AdoptedOn], a.[AdoptedUtc],
               COALESCE(u.[DisplayName], u.[Email]) AS [AdoptedBy], tn.[LegalName],
               a.[OwnPolicyId], o.[ObligationCode], a.[TitleEn], a.[TitleFr], a.[BodyEn], a.[BodyFr], o.[ReviewMonths],
               a.[FileKey], a.[FileName], a.[FileSize], a.[PageCount], a.[FileHash]
        FROM [tenant].[AdoptedPolicy] a
        JOIN [tenant].[Tenant] tn ON tn.[TenantId] = a.[TenantId]
        JOIN [tenant].[OwnPolicy] o ON o.[TenantId] = a.[TenantId] AND o.[OwnPolicyId] = a.[OwnPolicyId] AND o.[RemovedUtc] IS NULL
        JOIN [auth].[AppUser] u ON u.[UserId] = a.[AdoptedByUserId]
        WHERE a.[TenantId] = @TenantId AND a.[OwnPolicyId] = @OwnPolicyId
        ORDER BY a.[AdoptedPolicyId] DESC;
        RETURN;
    END;

    SELECT TOP (1) a.[AdoptedPolicyId], a.[TemplateVersionId], a.[ValuesJson], a.[AdoptedOn], a.[AdoptedUtc],
           COALESCE(u.[DisplayName], u.[Email]) AS [AdoptedBy], tn.[LegalName]
    FROM [tenant].[AdoptedPolicy] a
    JOIN [tenant].[Tenant] tn ON tn.[TenantId] = a.[TenantId]
    JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = a.[TemplateVersionId]
    JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId] AND t.[JurisdictionCode] = tn.[JurisdictionCode]
    JOIN [auth].[AppUser] u ON u.[UserId] = a.[AdoptedByUserId]
    WHERE a.[TenantId] = @TenantId AND t.[TemplateCode] = @TemplateCode
    ORDER BY a.[AdoptedPolicyId] DESC;
END;
