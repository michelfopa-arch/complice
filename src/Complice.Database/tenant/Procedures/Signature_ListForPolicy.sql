-- For the policy in force of one template: each active employee, whether they signed it, when they were last asked
-- by email (LastRequestedUtc) and when the owner was last shown a link for them (LastLinkUtc, QA2-009). Result 1: the policy in force (no row if never adopted). Result 2: employees.
-- @TemplateCode "own-{OwnPolicyId}" names one of the business's own policies (roadmap #40).
-- When the signature that counts is on paper only (QA-002), the Paper* columns say when it was signed, who recorded
-- it and when, and whether the signed sheet was uploaded; they are NULL for an electronic signature.
CREATE PROCEDURE [tenant].[Signature_ListForPolicy]
    @TenantId     INT,
    @TemplateCode VARCHAR(60)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OwnPolicyId INT = CASE WHEN @TemplateCode LIKE 'own-%' THEN TRY_CAST(SUBSTRING(@TemplateCode, 5, 20) AS INT) END;
    DECLARE @AdoptedPolicyId INT =
        (SELECT f.[AdoptedPolicyId]
         FROM [tenant].[fn_PoliciesInForce](@TenantId) f
         JOIN [rules].[Template] t ON t.[TemplateId] = f.[TemplateId]
         JOIN [tenant].[Tenant] tn ON tn.[TenantId] = @TenantId AND tn.[JurisdictionCode] = t.[JurisdictionCode]
         WHERE t.[TemplateCode] = @TemplateCode);
    IF @OwnPolicyId IS NOT NULL
        SET @AdoptedPolicyId = (SELECT [AdoptedPolicyId] FROM [tenant].[fn_PoliciesInForce](@TenantId) WHERE [OwnPolicyId] = @OwnPolicyId);

    SELECT @AdoptedPolicyId AS [AdoptedPolicyId] WHERE @AdoptedPolicyId IS NOT NULL;

    DECLARE @Signed TABLE ([EmployeeId] INT PRIMARY KEY, [SignedUtc] DATETIME2(0), [QuizAnswered] BIT, [PaperSignatureId] INT);
    INSERT INTO @Signed
    SELECT [EmployeeId], [SignedUtc], [QuizAnswered], [PaperSignatureId]
    FROM [tenant].[fn_SignaturesInForce](@TenantId)
    WHERE [AdoptedPolicyId] = @AdoptedPolicyId;

    SELECT e.[EmployeeId], e.[FullName], e.[Email], e.[PreferredCulture],
           s.[SignedUtc],
           (SELECT MAX(t.[CreatedUtc]) FROM [auth].[SigningToken] t
            WHERE t.[TenantId] = @TenantId AND t.[EmployeeId] = e.[EmployeeId] AND t.[AdoptedPolicyId] = @AdoptedPolicyId
              AND t.[IsShownLink] = 0) AS [LastRequestedUtc],
           ISNULL(s.[QuizAnswered], 0) AS [QuizAnswered],
           p.[PaperSignatureId],
           CAST(p.[SignedOn] AS DATETIME2(0)) AS [PaperSignedOn],
           u.[DisplayName] AS [PaperRecordedBy],   -- QA2-003: a name, never the sign-in email (null when the user has none)
           p.[RecordedUtc] AS [PaperRecordedUtc],
           CAST(CASE WHEN p.[FileKey] IS NULL THEN 0 ELSE 1 END AS BIT) AS [PaperHasFile],
           (SELECT MAX(t.[CreatedUtc]) FROM [auth].[SigningToken] t
            WHERE t.[TenantId] = @TenantId AND t.[EmployeeId] = e.[EmployeeId] AND t.[AdoptedPolicyId] = @AdoptedPolicyId
              AND t.[IsShownLink] = 1) AS [LastLinkUtc]
    FROM [tenant].[Employee] e
    LEFT JOIN @Signed s ON s.[EmployeeId] = e.[EmployeeId]
    LEFT JOIN [tenant].[PaperSignature] p ON p.[TenantId] = @TenantId AND p.[PaperSignatureId] = s.[PaperSignatureId]
    LEFT JOIN [auth].[AppUser] u ON u.[UserId] = p.[RecordedByUserId]
    WHERE e.[TenantId] = @TenantId AND e.[IsArchived] = 0 AND @AdoptedPolicyId IS NOT NULL
    ORDER BY e.[FullName];
END;
