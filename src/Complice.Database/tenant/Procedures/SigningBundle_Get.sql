-- What an employee sees on their signing page (roadmap #87). Runs on a connection for the token's business
-- (Row-Level Security); the app passes only the token's TenantId, EmployeeId and SigningTokenId.
-- BusinessClosed: the business closed its account (tenant.Tenant_Close); its links say so and offer nothing to do.
-- Result 1 also gives the employee's first day and how they were added (the rights box of a new hire, NH-03), and
-- NewerLinkEmailed: a later link was emailed to them (the page of a replaced link says so, NH-02).
-- RightsDoneOn (roadmap #103, the "Your rights" step of the new-hire checklist): the first day the person opened their
-- rights through the link (Ontario poster 'esa_poster_open', Québec CNESST page 'rights_open'), or, in Ontario, the
-- owner recorded the poster as given ('esa_poster').
-- Result 1: the employee and the business (with its logo, roadmap #33), and the name typed for the last signature
-- through this link (the next one starts with it). No row for an unknown employee.
-- Result 2: the policies the page deals with, in the suggested order (template SortOrder, then the business's own
-- policies): every policy this employee still has to sign (IsPending), the ones signed through this link
-- (SignedThroughLink), and for a one-policy link made before #87 that link's policy, even if it was replaced since
-- (IsInForce 0). SignedUtc: the signature of that policy that counts for the employee, if any (an earlier signature
-- of the same wording counts). For an own policy (roadmap #40) TemplateCode is "own-{OwnPolicyId}" and the text comes with it,
-- or for a PDF (roadmap #109) its file: FileKey, FileName, PageCount and FileHash (the fingerprint the signature records).
CREATE PROCEDURE [tenant].[SigningBundle_Get]
    @TenantId       INT,
    @EmployeeId     INT,
    @SigningTokenId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT e.[FullName], e.[PreferredCulture], tn.[LegalName], tn.[JurisdictionCode], tn.[LogoFileKey], tn.[LogoContentType],
           (SELECT TOP (1) k.[TypedName] FROM [tenant].[Acknowledgment] k
            WHERE k.[TenantId] = @TenantId AND k.[EmployeeId] = @EmployeeId AND k.[SigningTokenId] = @SigningTokenId
            ORDER BY k.[AcknowledgmentId] DESC) AS [LastTypedName],
           e.[StartedOn], e.[AddedAsNewHire], e.[CreatedUtc] AS [AddedUtc],
           CAST(CASE WHEN EXISTS (SELECT 1 FROM [auth].[SigningToken] n
                                  WHERE n.[TenantId] = @TenantId AND n.[EmployeeId] = @EmployeeId AND n.[SigningTokenId] > @SigningTokenId
                                    AND n.[Channel] IN ('email', 'reminder', 'renew')) THEN 1 ELSE 0 END AS BIT) AS [NewerLinkEmailed],
           (SELECT MIN(s.[DoneOn]) FROM [tenant].[NewHireStep] s
            WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = @EmployeeId
              AND s.[StepCode] IN (CASE tn.[JurisdictionCode] WHEN 'QC' THEN 'rights_open' ELSE 'esa_poster_open' END,
                                   CASE tn.[JurisdictionCode] WHEN 'QC' THEN 'rights_open' ELSE 'esa_poster' END)) AS [RightsDoneOn],
           tn.[IsArchived] AS [BusinessClosed]
    FROM [tenant].[Employee] e
    JOIN [tenant].[Tenant] tn ON tn.[TenantId] = e.[TenantId]
    WHERE e.[TenantId] = @TenantId AND e.[EmployeeId] = @EmployeeId;

    DECLARE @LinkPolicyId INT =
        (SELECT [AdoptedPolicyId] FROM [auth].[SigningToken]
         WHERE [SigningTokenId] = @SigningTokenId AND [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId);

    DECLARE @Pending TABLE ([AdoptedPolicyId] INT PRIMARY KEY);
    INSERT INTO @Pending SELECT [AdoptedPolicyId] FROM [tenant].[fn_PendingSignatures](@TenantId) WHERE [EmployeeId] = @EmployeeId;

    DECLARE @ThroughLink TABLE ([AdoptedPolicyId] INT PRIMARY KEY, [SignedUtc] DATETIME2(0));
    INSERT INTO @ThroughLink
    SELECT [AdoptedPolicyId], MIN([SignedUtc]) FROM [tenant].[Acknowledgment]
    WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [SigningTokenId] = @SigningTokenId
    GROUP BY [AdoptedPolicyId];

    SELECT a.[AdoptedPolicyId],
           COALESCE(t.[TemplateCode], 'own-' + CAST(a.[OwnPolicyId] AS VARCHAR(20))) AS [TemplateCode],
           a.[TemplateVersionId], a.[ValuesJson], a.[AdoptedOn], a.[OwnPolicyId],
           COALESCE(t.[TitleEn], a.[TitleEn], a.[TitleFr]) AS [TitleEn],
           COALESCE(t.[TitleFr], a.[TitleFr], a.[TitleEn]) AS [TitleFr],
           a.[BodyEn], a.[BodyFr], a.[FileKey], a.[FileName], a.[PageCount], a.[FileHash],
           CAST(CASE WHEN p.[AdoptedPolicyId] IS NULL THEN 0 ELSE 1 END AS BIT) AS [IsPending],
           CAST(CASE WHEN EXISTS (SELECT 1 FROM [tenant].[fn_PoliciesInForce](@TenantId) f
                                  WHERE f.[AdoptedPolicyId] = a.[AdoptedPolicyId]) THEN 1 ELSE 0 END AS BIT) AS [IsInForce],
           CAST(CASE WHEN l.[AdoptedPolicyId] IS NULL THEN 0 ELSE 1 END AS BIT) AS [SignedThroughLink],
           COALESCE(
               l.[SignedUtc],
               (SELECT MIN(k.[SignedUtc]) FROM [tenant].[Acknowledgment] k
                WHERE k.[TenantId] = @TenantId AND k.[EmployeeId] = @EmployeeId AND k.[AdoptedPolicyId] = a.[AdoptedPolicyId]),
               (SELECT s.[SignedUtc] FROM [tenant].[fn_SignaturesInForce](@TenantId) s
                WHERE s.[EmployeeId] = @EmployeeId AND s.[AdoptedPolicyId] = a.[AdoptedPolicyId])) AS [SignedUtc]
    FROM [tenant].[AdoptedPolicy] a
    LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = a.[TemplateVersionId]
    LEFT JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
    LEFT JOIN @Pending p ON p.[AdoptedPolicyId] = a.[AdoptedPolicyId]
    LEFT JOIN @ThroughLink l ON l.[AdoptedPolicyId] = a.[AdoptedPolicyId]
    WHERE a.[TenantId] = @TenantId
      AND (p.[AdoptedPolicyId] IS NOT NULL OR l.[AdoptedPolicyId] IS NOT NULL OR a.[AdoptedPolicyId] = @LinkPolicyId)
      AND EXISTS (SELECT 1 FROM [tenant].[Employee] e WHERE e.[TenantId] = @TenantId AND e.[EmployeeId] = @EmployeeId)
    ORDER BY CASE WHEN t.[SortOrder] IS NULL THEN 1 ELSE 0 END, t.[SortOrder], a.[OwnPolicyId], a.[AdoptedPolicyId];

    -- Result 3 (roadmap #39): the business's own trainings the page deals with, after the policies: each one this
    -- person has to take (IsPending, the latest version) and each one completed through this link (that version,
    -- CompletedUtc). Opened: the version to take was already opened through a link (the confirm button is enabled).
    SELECT v.[OwnTrainingId], v.[OwnTrainingVersionId], v.[Title], v.[Culture], v.[Kind], v.[FileName], v.[PageCount],
           v.[VideoUrl], v.[VideoHost], v.[QuizJson], v.[ContentHash],
           CAST(CASE WHEN x.[IsPending] = 1 THEN 1 ELSE 0 END AS BIT) AS [IsPending], x.[CompletedUtc],
           CAST(CASE WHEN x.[IsPending] = 1 AND EXISTS (SELECT 1 FROM [tenant].[TrainingAssignment] a
                                                         WHERE a.[TenantId] = @TenantId AND a.[TrainingAssignmentId] = x.[TrainingAssignmentId]
                                                           AND a.[OpenedVersionId] = v.[OwnTrainingVersionId]) THEN 1 ELSE 0 END AS BIT) AS [Opened]
    FROM (SELECT p.[OwnTrainingVersionId], 1 AS [IsPending], CAST(NULL AS DATETIME2(0)) AS [CompletedUtc], p.[TrainingAssignmentId]
          FROM [tenant].[fn_PendingTrainings](@TenantId) p WHERE p.[EmployeeId] = @EmployeeId
          UNION ALL
          SELECT c.[OwnTrainingVersionId], 0, MIN(c.[CompletedUtc]), NULL
          FROM [tenant].[TrainingCompletion] c
          WHERE c.[TenantId] = @TenantId AND c.[EmployeeId] = @EmployeeId AND c.[SigningTokenId] = @SigningTokenId
          GROUP BY c.[OwnTrainingVersionId]) x
    JOIN [tenant].[OwnTrainingVersion] v ON v.[TenantId] = @TenantId AND v.[OwnTrainingVersionId] = x.[OwnTrainingVersionId]
    ORDER BY v.[OwnTrainingId];
END;
