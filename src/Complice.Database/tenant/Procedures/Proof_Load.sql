-- Everything needed to check a business's journal (roadmap #93; Complice.Core.Proof.ProofChain.Verify): its entries
-- in Seq order, its chain head, and the raw proof rows the entries record. Run on a connection for that tenant.
CREATE PROCEDURE [tenant].[Proof_Load]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [ActivityId], [TenantId], [OccurredUtc], [ActorKind], [ActorUserId], [ActorEmployeeId], [Action], [SubjectKind],
           [SubjectId], [EmployeeId], [Detail], [RecordId], [EmployerSignedIn], [Seq], [RecordHash], [PayloadHash],
           [PrevHash], [EntryHash], [ErasedBySeq]
    FROM [tenant].[ActivityLog] WHERE [TenantId] = @TenantId ORDER BY [Seq];

    SELECT [TenantId], [LastSeq], [LastHash] FROM [ops].[ProofChainHead] WHERE [TenantId] = @TenantId;

    SELECT [AcknowledgmentId], [TenantId], [EmployeeId], [AdoptedPolicyId], [SignedUtc], [TypedName], [Culture], [DocumentHash],
           [IpAddress], [UserAgent], [QuizJson], [SigningTokenId], [NameEntry]
    FROM [tenant].[Acknowledgment] WHERE [TenantId] = @TenantId;

    SELECT [PaperSignatureId], [TenantId], [EmployeeId], [AdoptedPolicyId], [SignedOn], [Culture], [FileKey], [FileName],
           [ContentType], [FileHash], [RecordedUtc], [RecordedByUserId], [SheetId], [RemovedUtc], [RemovedByUserId]
    FROM [tenant].[PaperSignature] WHERE [TenantId] = @TenantId;

    SELECT [AdoptedPolicyId], [TenantId], [TemplateVersionId], [ValuesJson], [AdoptedOn], [AdoptedUtc], [AdoptedByUserId],
           [ContentHashEn], [ContentHashFr], [OwnPolicyId], [TitleEn], [TitleFr], [BodyEn], [BodyFr], [FormOpenedUtc], [AdoptedVia]
    FROM [tenant].[AdoptedPolicy] WHERE [TenantId] = @TenantId;

    -- Roadmap #102: contracts as uploaded, pages initialled and signatures.
    SELECT [ContractId], [TenantId], [Title], [Description], [FileKey], [FileName], [FileSize], [PageCount], [FileHash], [CreatedUtc], [CreatedByUserId]
    FROM [tenant].[Contract] WHERE [TenantId] = @TenantId;

    SELECT [ContractInitialId], [TenantId], [ContractSignerId], [Party], [EmployeeId], [UserId], [PageNumber], [InitialledUtc], [Method],
           [InitialsText], [MarkFileKey], [MarkHash], [ContractTokenId]
    FROM [tenant].[ContractInitial] WHERE [TenantId] = @TenantId;

    SELECT [ContractSignatureId], [TenantId], [ContractSignerId], [Party], [EmployeeId], [UserId], [SignedUtc], [TypedName], [NameEntry],
           [Culture], [DocumentHash], [Method], [MarkFileKey], [MarkHash], [IpAddress], [UserAgent], [ContractTokenId]
    FROM [tenant].[ContractSignature] WHERE [TenantId] = @TenantId;
END;
