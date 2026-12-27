-- Deletes every row of a closed business, on a connection for that tenant. Refuses unless the business was closed
-- and its waiting period is over (ops.TenantClosure), so it can never delete a live business. Safe to run again.
-- Files are deleted by the app afterwards, which then calls ops.TenantClosure_MarkPurged.
-- Errors: 50092 NOT_DUE.
CREATE PROCEDURE [tenant].[Tenant_Purge]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM [ops].[TenantClosure] WHERE [TenantId] = @TenantId AND [PurgeAfterUtc] <= SYSUTCDATETIME())
        THROW 50092, N'NOT_DUE', 1;

    BEGIN TRANSACTION;

    -- The journal first: it points to employees and users (roadmap #45). Then its chain head (roadmap #93); the nightly
    -- sealed copies keep only the business number, a count and a fingerprint.
    DELETE FROM [tenant].[ActivityLog] WHERE [TenantId] = @TenantId;
    DELETE FROM [ops].[ProofChainHead] WHERE [TenantId] = @TenantId;
    DELETE FROM [auth].[Invitation] WHERE [TenantId] = @TenantId;
    DELETE FROM [auth].[CalendarFeed] WHERE [TenantId] = @TenantId;
    DELETE FROM [ops].[ReminderLog] WHERE [TenantId] = @TenantId;
    DELETE FROM [ops].[TrialEmail] WHERE [TenantId] = @TenantId;
    DELETE FROM [ops].[PolicyUpdateEmail] WHERE [TenantId] = @TenantId;
    DELETE FROM [ops].[TrialExtension] WHERE [TenantId] = @TenantId;
    DELETE FROM [ops].[ContractorReminder] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[ContractorDocument] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[Contractor] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[KeyPerson] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[NewHireStep] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[PosterRecord] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[TrainingRecord] WHERE [TenantId] = @TenantId;
    -- Roadmap #39: after the records that point to the completions; the files go with the business's folder.
    DELETE FROM [tenant].[TrainingCompletion] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[TrainingAssignment] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[OwnTrainingVersion] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[OwnTraining] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[PaperSignature] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[Acknowledgment] WHERE [TenantId] = @TenantId;
    -- Contracts (roadmap #102): proof rows, then the links they point to, then the copies and the contracts.
    DELETE FROM [tenant].[ContractInitial] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[ContractSignature] WHERE [TenantId] = @TenantId;
    DELETE FROM [auth].[ContractToken] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[ContractSigner] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[Contract] WHERE [TenantId] = @TenantId;
    -- After Acknowledgment, which points to the link used (roadmap #87).
    DELETE FROM [auth].[SigningToken] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[Employee] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[AdoptedPolicy] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[OwnPolicyDraft] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[PolicyDraft] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[OwnPolicy] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[ObligationEvidence] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[TenantProfileAnswer] WHERE [TenantId] = @TenantId;
    DELETE FROM [billing].[PolicyPurchase] WHERE [TenantId] = @TenantId;
    DELETE FROM [billing].[PurchaseAcceptance] WHERE [TenantId] = @TenantId;
    DELETE FROM [auth].[TermsAcceptance] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[ComplaintCase] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[PrivacyIncident] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[PrivacyRequest] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[JobPosting] WHERE [TenantId] = @TenantId;
    DELETE FROM [billing].[Subscription] WHERE [TenantId] = @TenantId;
    DELETE FROM [billing].[StripeEvent] WHERE [TenantId] = @TenantId;
    DELETE FROM [ops].[ContactMessage] WHERE [TenantId] = @TenantId;
    DELETE FROM [ops].[SupportTicket] WHERE [TenantId] = @TenantId;
    UPDATE [auth].[AppUser] SET [TenantId] = NULL WHERE [TenantId] = @TenantId;
    UPDATE [auth].[AppUser] SET [CurrentClientTenantId] = NULL WHERE [CurrentClientTenantId] = @TenantId;
    DELETE FROM [auth].[PracticeClient] WHERE [TenantId] = @TenantId;
    DELETE FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId;

    COMMIT TRANSACTION;
END;
