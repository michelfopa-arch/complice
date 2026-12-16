-- The facts behind signatures, for the signature certificate the owner prints and the receipt the employee keeps
-- (roadmap #93). Read only: Acknowledgment, PaperSignature and the SigningToken used. Runs on a connection for the
-- business (Row-Level Security) and filters on @TenantId too, so another business's id gives no row.
-- Give one of: @AcknowledgmentId (one electronic signature), @PaperSignatureId (one paper record, not removed), or
-- @SigningTokenId (every electronic signature made through that link, for the receipt on the signing page).
-- One row a signature, oldest first. The adoption's answers and own text come with it, so the app rebuilds the exact
-- text signed (Complice.Core.Proof.ProofText) and checks it against DocumentHash before printing it. Policy*: the PDF of an
-- own policy that is a file (roadmap #109); its signatures record the file's SHA-256 (PolicyFileHash) as DocumentHash.
-- Link*: how the link reached the person (Channel, the address it was emailed to, who made it, a name or NULL);
-- LinkIsShown covers links made before #87 (Channel NULL). Paper*: the sheet's date, who recorded it and when, and
-- the scan's key and name, if uploaded, and its SHA-256 computed at upload (PaperFileHash; NULL before slice 4).
-- Journal*: the journal entry that recorded the signature (policy.signed or paper.recorded, tenant.ActivityLog): its
-- number and fingerprint; NULL for signatures made before the journal. EmployerSignedIn: for policy.signed, whether
-- the signing browser was also signed in to Complice as a user of this business.
CREATE PROCEDURE [tenant].[SignatureProof_Get]
    @TenantId         INT,
    @AcknowledgmentId INT = NULL,
    @PaperSignatureId INT = NULL,
    @SigningTokenId   INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [AcknowledgmentId], [PaperSignatureId], [EmployeeId], [EmployeeName], [EmployeeEmail], [LegalName], [JurisdictionCode],
           [AdoptedPolicyId], [TemplateCode], [TemplateVersionId], [VersionLabel], [ValuesJson], [AdoptedOn], [OwnPolicyId],
           [TitleEn], [TitleFr], [BodyEn], [BodyFr], [PolicyFileKey], [PolicyFileName], [PolicyPageCount], [PolicyFileHash], [SignedUtc], [Culture], [TypedName], [DocumentHash], [IpAddress], [UserAgent],
           [QuizJson], [NameEntry], [SigningTokenId], [LinkChannel], [LinkIsShown], [LinkSentTo], [LinkCreatedUtc], [LinkCreatedBy],
           [PaperRecordedUtc], [PaperRecordedBy], [PaperFileKey], [PaperFileName], [PaperFileHash],
           j.[Seq] AS [JournalSeq], j.[EntryHash] AS [JournalEntryHash], j.[EmployerSignedIn]
    FROM (
        SELECT k.[AcknowledgmentId], CAST(NULL AS INT) AS [PaperSignatureId], k.[EmployeeId],
               e.[FullName] AS [EmployeeName], e.[Email] AS [EmployeeEmail], tn.[LegalName], tn.[JurisdictionCode],
               a.[AdoptedPolicyId], COALESCE(t.[TemplateCode], 'own-' + CAST(a.[OwnPolicyId] AS VARCHAR(20))) AS [TemplateCode],
               a.[TemplateVersionId], v.[VersionLabel], a.[ValuesJson], a.[AdoptedOn], a.[OwnPolicyId],
               COALESCE(t.[TitleEn], a.[TitleEn], a.[TitleFr]) AS [TitleEn], COALESCE(t.[TitleFr], a.[TitleFr], a.[TitleEn]) AS [TitleFr],
               a.[BodyEn], a.[BodyFr], a.[FileKey] AS [PolicyFileKey], a.[FileName] AS [PolicyFileName], a.[PageCount] AS [PolicyPageCount], a.[FileHash] AS [PolicyFileHash],
               k.[SignedUtc], k.[Culture], k.[TypedName], k.[DocumentHash], k.[IpAddress], k.[UserAgent], k.[QuizJson], k.[NameEntry],
               k.[SigningTokenId], tok.[Channel] AS [LinkChannel], tok.[IsShownLink] AS [LinkIsShown], tok.[SentTo] AS [LinkSentTo],
               tok.[CreatedUtc] AS [LinkCreatedUtc], lu.[DisplayName] AS [LinkCreatedBy],
               CAST(NULL AS DATETIME2(0)) AS [PaperRecordedUtc], CAST(NULL AS NVARCHAR(200)) AS [PaperRecordedBy],
               CAST(NULL AS NVARCHAR(400)) AS [PaperFileKey], CAST(NULL AS NVARCHAR(200)) AS [PaperFileName],
               CAST(NULL AS BINARY(32)) AS [PaperFileHash]
        FROM [tenant].[Acknowledgment] k
        JOIN [tenant].[Employee] e ON e.[TenantId] = @TenantId AND e.[EmployeeId] = k.[EmployeeId]
        JOIN [tenant].[Tenant] tn ON tn.[TenantId] = @TenantId
        JOIN [tenant].[AdoptedPolicy] a ON a.[TenantId] = @TenantId AND a.[AdoptedPolicyId] = k.[AdoptedPolicyId]
        LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = a.[TemplateVersionId]
        LEFT JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
        LEFT JOIN [auth].[SigningToken] tok ON tok.[TenantId] = @TenantId AND tok.[SigningTokenId] = k.[SigningTokenId]
        LEFT JOIN [auth].[AppUser] lu ON lu.[UserId] = tok.[CreatedByUserId]
        WHERE k.[TenantId] = @TenantId
          AND (k.[AcknowledgmentId] = @AcknowledgmentId OR k.[SigningTokenId] = @SigningTokenId)

        UNION ALL

        SELECT NULL, p.[PaperSignatureId], p.[EmployeeId],
               e.[FullName], e.[Email], tn.[LegalName], tn.[JurisdictionCode],
               a.[AdoptedPolicyId], COALESCE(t.[TemplateCode], 'own-' + CAST(a.[OwnPolicyId] AS VARCHAR(20))),
               a.[TemplateVersionId], v.[VersionLabel], a.[ValuesJson], a.[AdoptedOn], a.[OwnPolicyId],
               COALESCE(t.[TitleEn], a.[TitleEn], a.[TitleFr]), COALESCE(t.[TitleFr], a.[TitleFr], a.[TitleEn]),
               a.[BodyEn], a.[BodyFr], a.[FileKey], a.[FileName], a.[PageCount], a.[FileHash],
               CAST(p.[SignedOn] AS DATETIME2(0)), p.[Culture], NULL, NULL, NULL, NULL, NULL, NULL,
               NULL, NULL, NULL, NULL, NULL, NULL,
               p.[RecordedUtc], u.[DisplayName], p.[FileKey], p.[FileName], p.[FileHash]
        FROM [tenant].[PaperSignature] p
        JOIN [tenant].[Employee] e ON e.[TenantId] = @TenantId AND e.[EmployeeId] = p.[EmployeeId]
        JOIN [tenant].[Tenant] tn ON tn.[TenantId] = @TenantId
        JOIN [tenant].[AdoptedPolicy] a ON a.[TenantId] = @TenantId AND a.[AdoptedPolicyId] = p.[AdoptedPolicyId]
        LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = a.[TemplateVersionId]
        LEFT JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
        LEFT JOIN [auth].[AppUser] u ON u.[UserId] = p.[RecordedByUserId]
        WHERE p.[TenantId] = @TenantId AND p.[PaperSignatureId] = @PaperSignatureId AND p.[RemovedUtc] IS NULL
    ) s
    OUTER APPLY (SELECT TOP (1) l.[Seq], l.[EntryHash], l.[EmployerSignedIn]
                 FROM [tenant].[ActivityLog] l
                 WHERE l.[TenantId] = @TenantId
                   AND ((s.[AcknowledgmentId] IS NOT NULL AND l.[Action] = 'policy.signed' AND l.[RecordId] = s.[AcknowledgmentId])
                     OR (s.[PaperSignatureId] IS NOT NULL AND l.[Action] = 'paper.recorded' AND l.[RecordId] = s.[PaperSignatureId]))
                 ORDER BY l.[Seq]) j
    ORDER BY [SignedUtc], [AcknowledgmentId];
END;
