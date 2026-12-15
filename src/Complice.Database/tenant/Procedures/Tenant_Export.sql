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
    SELECT * FROM [tenant].[AdoptedPolicy] WHERE [TenantId] = @TenantId ORDER BY [AdoptedPolicyId];
    SELECT * FROM [tenant].[Acknowledgment] WHERE [TenantId] = @TenantId ORDER BY [AcknowledgmentId];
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
           [CaiNotifiedOn], [PeopleNotifiedOn], [Measures], [CreatedUtc]
    FROM [tenant].[PrivacyIncident] WHERE [TenantId] = @TenantId ORDER BY [PrivacyIncidentId];
    SELECT * FROM [tenant].[OwnPolicy] WHERE [TenantId] = @TenantId ORDER BY [OwnPolicyId];
    SELECT a.[AcceptedUtc], u.[Email], a.[Kind], a.[Item], a.[TermsVersion], a.[Culture]
    FROM [billing].[PurchaseAcceptance] a JOIN [auth].[AppUser] u ON u.[UserId] = a.[UserId]
    WHERE a.[TenantId] = @TenantId ORDER BY a.[PurchaseAcceptanceId];
    -- Signatures on paper (QA-002), removed ones included: RecordedByUserId and RemovedByUserId are in team.csv.
    SELECT * FROM [tenant].[PaperSignature] WHERE [TenantId] = @TenantId ORDER BY [PaperSignatureId];
    -- Key people (roadmap #87): UpdatedByUserId is in team.csv.
    SELECT * FROM [tenant].[KeyPerson] WHERE [TenantId] = @TenantId ORDER BY [RoleCode];
END;
