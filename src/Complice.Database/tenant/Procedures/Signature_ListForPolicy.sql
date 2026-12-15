-- For the policy in force of one template: each active employee, whether they signed it, when they were last asked
-- by email (LastRequestedUtc) and when the owner was last shown a link for them (LastLinkUtc, QA2-009). Result 1: the policy in force (no row if never adopted). Result 2: employees.
-- @TemplateCode "own-{OwnPolicyId}" names one of the business's own policies (roadmap #40).
-- A per-person link (roadmap #87) counts for this policy when it was made after the policy was adopted.
-- When the signature that counts is on paper only (QA-002), the Paper* columns say when it was signed, who recorded
-- it and when, and whether the signed sheet was uploaded; they are NULL for an electronic signature.
-- Link* (roadmap #87): for an electronic signature made through a link that records it, how the link reached the
-- person: its Channel, the address it was emailed to (SentTo), when it was made, and who made it (a name or NULL).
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

    DECLARE @AdoptedUtc DATETIME2(0), @TemplateId INT, @PolicyOwnId INT;
    SELECT @AdoptedUtc = a.[AdoptedUtc], @TemplateId = v.[TemplateId], @PolicyOwnId = a.[OwnPolicyId]
    FROM [tenant].[AdoptedPolicy] a
    LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = a.[TemplateVersionId]
    WHERE a.[TenantId] = @TenantId AND a.[AdoptedPolicyId] = @AdoptedPolicyId;

    DECLARE @Signed TABLE ([EmployeeId] INT PRIMARY KEY, [SignedUtc] DATETIME2(0), [QuizAnswered] BIT, [PaperSignatureId] INT);
    INSERT INTO @Signed
    SELECT [EmployeeId], [SignedUtc], [QuizAnswered], [PaperSignatureId]
    FROM [tenant].[fn_SignaturesInForce](@TenantId)
    WHERE [AdoptedPolicyId] = @AdoptedPolicyId;

    -- The links that concern this policy: made for it (before #87), or per-person links made since it was adopted.
    DECLARE @Links TABLE ([EmployeeId] INT, [CreatedUtc] DATETIME2(0), [IsEmailed] BIT);
    INSERT INTO @Links
    SELECT t.[EmployeeId], t.[CreatedUtc],
           CAST(CASE WHEN t.[Channel] IN ('email', 'reminder', 'renew') OR (t.[Channel] IS NULL AND t.[IsShownLink] = 0) THEN 1 ELSE 0 END AS BIT)
    FROM [auth].[SigningToken] t
    WHERE t.[TenantId] = @TenantId AND (t.[Channel] IS NULL OR t.[Channel] <> 'continue')
      AND (t.[AdoptedPolicyId] = @AdoptedPolicyId OR (t.[AdoptedPolicyId] IS NULL AND t.[CreatedUtc] >= @AdoptedUtc));

    SELECT e.[EmployeeId], e.[FullName], e.[Email], e.[PreferredCulture],
           s.[SignedUtc],
           (SELECT MAX(l.[CreatedUtc]) FROM @Links l WHERE l.[EmployeeId] = e.[EmployeeId] AND l.[IsEmailed] = 1) AS [LastRequestedUtc],
           ISNULL(s.[QuizAnswered], 0) AS [QuizAnswered],
           p.[PaperSignatureId],
           CAST(p.[SignedOn] AS DATETIME2(0)) AS [PaperSignedOn],
           u.[DisplayName] AS [PaperRecordedBy],   -- QA2-003: a name, never the sign-in email (null when the user has none)
           p.[RecordedUtc] AS [PaperRecordedUtc],
           CAST(CASE WHEN p.[FileKey] IS NULL THEN 0 ELSE 1 END AS BIT) AS [PaperHasFile],
           (SELECT MAX(l.[CreatedUtc]) FROM @Links l WHERE l.[EmployeeId] = e.[EmployeeId] AND l.[IsEmailed] = 0) AS [LastLinkUtc],
           link.[Channel] AS [LinkChannel], link.[SentTo] AS [LinkSentTo], link.[CreatedUtc] AS [LinkCreatedUtc],
           lu.[DisplayName] AS [LinkCreatedBy],
           -- Roadmap #87: the records made from the same combined sheet, still counting (this one included).
           (SELECT COUNT(*) FROM [tenant].[PaperSignature] sp WHERE sp.[TenantId] = @TenantId AND sp.[SheetId] = p.[SheetId] AND sp.[RemovedUtc] IS NULL) AS [PaperSheetCount],
           -- Roadmap #93: the electronic signature that counts, for its signature certificate.
           ack.[AcknowledgmentId]
    FROM [tenant].[Employee] e
    LEFT JOIN @Signed s ON s.[EmployeeId] = e.[EmployeeId]
    LEFT JOIN [tenant].[PaperSignature] p ON p.[TenantId] = @TenantId AND p.[PaperSignatureId] = s.[PaperSignatureId]
    LEFT JOIN [auth].[AppUser] u ON u.[UserId] = p.[RecordedByUserId]
    -- The link behind the electronic signature that counts (the first one, as SignedUtc).
    OUTER APPLY (SELECT TOP (1) t.[Channel], t.[SentTo], t.[CreatedUtc], t.[CreatedByUserId]
                 FROM [tenant].[Acknowledgment] k
                 JOIN [tenant].[AdoptedPolicy] a ON a.[TenantId] = @TenantId AND a.[AdoptedPolicyId] = k.[AdoptedPolicyId]
                 LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = a.[TemplateVersionId]
                 JOIN [auth].[SigningToken] t ON t.[SigningTokenId] = k.[SigningTokenId] AND t.[TenantId] = @TenantId
                 WHERE k.[TenantId] = @TenantId AND k.[EmployeeId] = e.[EmployeeId] AND k.[SignedUtc] = s.[SignedUtc]
                   AND s.[PaperSignatureId] IS NULL AND t.[Channel] IS NOT NULL
                   AND (v.[TemplateId] = @TemplateId OR a.[OwnPolicyId] = @PolicyOwnId)
                 ORDER BY k.[AcknowledgmentId]) link
    LEFT JOIN [auth].[AppUser] lu ON lu.[UserId] = link.[CreatedByUserId]
    -- The electronic signature that counts (the first one, as SignedUtc), with or without a link.
    OUTER APPLY (SELECT TOP (1) k.[AcknowledgmentId]
                 FROM [tenant].[Acknowledgment] k
                 JOIN [tenant].[AdoptedPolicy] a ON a.[TenantId] = @TenantId AND a.[AdoptedPolicyId] = k.[AdoptedPolicyId]
                 LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = a.[TemplateVersionId]
                 WHERE k.[TenantId] = @TenantId AND k.[EmployeeId] = e.[EmployeeId] AND k.[SignedUtc] = s.[SignedUtc]
                   AND s.[PaperSignatureId] IS NULL
                   AND (v.[TemplateId] = @TemplateId OR a.[OwnPolicyId] = @PolicyOwnId)
                 ORDER BY k.[AcknowledgmentId]) ack
    WHERE e.[TenantId] = @TenantId AND e.[IsArchived] = 0 AND @AdoptedPolicyId IS NOT NULL
    ORDER BY e.[FullName];
END;
