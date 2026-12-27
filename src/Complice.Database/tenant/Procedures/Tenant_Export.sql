-- Everything stored for one business, for the owner's export (roadmap #13). Run on a connection for that tenant.
-- One result set per table, in the order Complice.Core.Account.ExportData.Tables names them. SELECT * on purpose:
-- a column added later is exported without touching this procedure. The app leaves out binary columns (hashes).
CREATE PROCEDURE [tenant].[Tenant_Export]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT * FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId;
    SELECT * FROM [tenant].[TenantProfileAnswer] WHERE [TenantId] = @TenantId ORDER BY [QuestionCode];
    SELECT [UserId], [Email], [DisplayName], [Role], [PreferredCulture], [CreatedUtc], [LastSignInUtc]
    FROM [auth].[AppUser] WHERE [TenantId] = @TenantId ORDER BY [UserId];
    SELECT * FROM [tenant].[Employee] WHERE [TenantId] = @TenantId ORDER BY [EmployeeId];
    SELECT *, LOWER(CONVERT(CHAR(64), [FileHash], 2)) AS [FileHashHex] FROM [tenant].[AdoptedPolicy] WHERE [TenantId] = @TenantId ORDER BY [AdoptedPolicyId];
    -- Each signature with how its link reached the person (roadmap #87): the channel and the full address it went to.
    SELECT k.*, t.[Channel] AS [LinkChannel], t.[SentTo] AS [LinkSentTo], t.[CreatedUtc] AS [LinkCreatedUtc]
    FROM [tenant].[Acknowledgment] k
    LEFT JOIN [auth].[SigningToken] t ON t.[SigningTokenId] = k.[SigningTokenId] AND t.[TenantId] = @TenantId
    WHERE k.[TenantId] = @TenantId ORDER BY k.[AcknowledgmentId];
    SELECT * FROM [tenant].[ObligationEvidence] WHERE [TenantId] = @TenantId ORDER BY [EvidenceId];
    SELECT * FROM [tenant].[TrainingRecord] WHERE [TenantId] = @TenantId ORDER BY [TrainingRecordId];
    SELECT * FROM [tenant].[PosterRecord] WHERE [TenantId] = @TenantId ORDER BY [PosterRecordId];
    SELECT * FROM [tenant].[NewHireStep] WHERE [TenantId] = @TenantId ORDER BY [NewHireStepId];
    SELECT [PlanCode], [Status], [CurrentPeriodEndUtc], [CancelAtPeriodEnd], [UpdatedUtc]
    FROM [billing].[Subscription] WHERE [TenantId] = @TenantId;
    SELECT t.[TemplateCode], p.[AmountCents], p.[Currency], p.[PurchasedUtc], p.[UpdatesUntilUtc], p.[RefundedUtc]
    FROM [billing].[PolicyPurchase] p LEFT JOIN [rules].[Template] t ON t.[TemplateId] = p.[TemplateId]
    WHERE p.[TenantId] = @TenantId ORDER BY p.[PolicyPurchaseId];
    SELECT [Reference], [ReceivedOn], [InvestigatorKind], [InvestigationStartedOn], [InvestigationEndedOn], [ResultsSentOn], [CreatedUtc]
    FROM [tenant].[ComplaintCase] WHERE [TenantId] = @TenantId ORDER BY [ComplaintCaseId];
    SELECT [Reference], [OccurredOn], [DiscoveredOn], [Circumstances], [InformationKinds], [PeopleCount], [SeriousRisk],
           [RiskReasons], [CaiNotifiedOn], [PeopleNotifiedOn], [PublicNotice], [Measures], [CreatedUtc]
    FROM [tenant].[PrivacyIncident] WHERE [TenantId] = @TenantId ORDER BY [PrivacyIncidentId];
    SELECT * FROM [tenant].[OwnPolicy] WHERE [TenantId] = @TenantId ORDER BY [OwnPolicyId];
    SELECT a.[AcceptedUtc], u.[Email], a.[Kind], a.[Item], a.[TermsVersion], a.[Culture]
    FROM [billing].[PurchaseAcceptance] a JOIN [auth].[AppUser] u ON u.[UserId] = a.[UserId]
    WHERE a.[TenantId] = @TenantId ORDER BY a.[PurchaseAcceptanceId];
    -- Signatures on paper (QA-002), removed ones included: RecordedByUserId and RemovedByUserId are in team.csv.
    SELECT * FROM [tenant].[PaperSignature] WHERE [TenantId] = @TenantId ORDER BY [PaperSignatureId];
    -- Key people (roadmap #87): UpdatedByUserId is in team.csv.
    SELECT * FROM [tenant].[KeyPerson] WHERE [TenantId] = @TenantId ORDER BY [RoleCode];
    -- The journal (roadmaps #45, #93), in order, with its fingerprints as lowercase hex (the app leaves out binary
    -- columns), so anyone can check the chain from the export alone.
    SELECT *, LOWER(CONVERT(CHAR(64), [RecordHash], 2)) AS [RecordHashHex], LOWER(CONVERT(CHAR(64), [PayloadHash], 2)) AS [PayloadHashHex],
           LOWER(CONVERT(CHAR(64), [PrevHash], 2)) AS [PrevHashHex], LOWER(CONVERT(CHAR(64), [EntryHash], 2)) AS [EntryHashHex]
    FROM [tenant].[ActivityLog] WHERE [TenantId] = @TenantId ORDER BY [Seq];
    -- Contracts (roadmap #102): the uploaded files and the signed copies (FileKey columns: the files are in the ZIP),
    -- each copy, each page initialled and each signature with its fingerprints as lowercase hex.
    SELECT *, LOWER(CONVERT(CHAR(64), [FileHash], 2)) AS [FileHashHex] FROM [tenant].[Contract] WHERE [TenantId] = @TenantId ORDER BY [ContractId];
    SELECT *, LOWER(CONVERT(CHAR(64), [SignedFileHash], 2)) AS [SignedFileHashHex]
    FROM [tenant].[ContractSigner] WHERE [TenantId] = @TenantId ORDER BY [ContractSignerId];
    SELECT *, LOWER(CONVERT(CHAR(64), [MarkHash], 2)) AS [MarkHashHex]
    FROM [tenant].[ContractInitial] WHERE [TenantId] = @TenantId ORDER BY [ContractInitialId];
    SELECT g.*, LOWER(CONVERT(CHAR(64), g.[DocumentHash], 2)) AS [DocumentHashHex], LOWER(CONVERT(CHAR(64), g.[MarkHash], 2)) AS [MarkHashHex],
           t.[Channel] AS [LinkChannel], t.[SentTo] AS [LinkSentTo], t.[CreatedUtc] AS [LinkCreatedUtc]
    FROM [tenant].[ContractSignature] g
    LEFT JOIN [auth].[ContractToken] t ON t.[ContractTokenId] = g.[ContractTokenId] AND t.[TenantId] = @TenantId
    WHERE g.[TenantId] = @TenantId ORDER BY g.[ContractSignatureId];
    -- Contractors and their documents, removed ones included (roadmap #101): the users' ids are in team.csv.
    SELECT * FROM [tenant].[Contractor] WHERE [TenantId] = @TenantId ORDER BY [ContractorId];
    SELECT * FROM [tenant].[ContractorDocument] WHERE [TenantId] = @TenantId ORDER BY [ContractorDocumentId];
    -- Quality round 5: own policies still waiting as drafts (roadmap #109), their PDF in the ZIP (FileKey) and its
    -- fingerprint as lowercase hex.
    SELECT *, LOWER(CONVERT(CHAR(64), [FileHash], 2)) AS [FileHashHex]
    FROM [tenant].[OwnPolicyDraft] WHERE [TenantId] = @TenantId ORDER BY [OwnPolicyDraftId];
    -- Roadmap #87, slice E: answers typed in a policy's form and not adopted yet.
    SELECT * FROM [tenant].[PolicyDraft] WHERE [TenantId] = @TenantId ORDER BY [TemplateCode];
    -- Roadmap #39: the trainings the business imported, every version (its PDF in the ZIP through FileKey, its
    -- fingerprints as lowercase hex), who each was sent to, and each completion with how its link reached the person.
    SELECT * FROM [tenant].[OwnTraining] WHERE [TenantId] = @TenantId ORDER BY [OwnTrainingId];
    SELECT *, LOWER(CONVERT(CHAR(64), [FileSha256], 2)) AS [FileSha256Hex], LOWER(CONVERT(CHAR(64), [ContentHash], 2)) AS [ContentHashHex]
    FROM [tenant].[OwnTrainingVersion] WHERE [TenantId] = @TenantId ORDER BY [OwnTrainingVersionId];
    SELECT * FROM [tenant].[TrainingAssignment] WHERE [TenantId] = @TenantId ORDER BY [TrainingAssignmentId];
    SELECT c.*, LOWER(CONVERT(CHAR(64), c.[ContentHash], 2)) AS [ContentHashHex],
           t.[Channel] AS [LinkChannel], t.[SentTo] AS [LinkSentTo], t.[CreatedUtc] AS [LinkCreatedUtc]
    FROM [tenant].[TrainingCompletion] c
    LEFT JOIN [auth].[SigningToken] t ON t.[SigningTokenId] = c.[SigningTokenId] AND t.[TenantId] = @TenantId
    WHERE c.[TenantId] = @TenantId ORDER BY c.[TrainingCompletionId];
    -- Roadmap #121: job postings written with the Ontario job posting builder.
    SELECT * FROM [tenant].[JobPosting] WHERE [TenantId] = @TenantId ORDER BY [JobPostingId];
    -- Roadmap #92: requests to see, copy or correct personal information (Québec).
    SELECT [Reference], [RequesterKind], [RequestKind], [ReceivedOn], [AnsweredOn], [Answer], [Notes], [CreatedUtc]
    FROM [tenant].[PrivacyRequest] WHERE [TenantId] = @TenantId ORDER BY [PrivacyRequestId];
END;
