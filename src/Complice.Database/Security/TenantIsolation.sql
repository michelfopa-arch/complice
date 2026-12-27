-- Row-Level Security safety net (AD-4, AD-27).
-- The app sets SESSION_CONTEXT(N'TenantId') when it opens a connection for a signed-in user.
-- Tenant tables only show rows of that tenant, even if a procedure forgets its @TenantId filter (filter predicate),
-- and a connection for one tenant cannot write a row for another tenant (block predicates, roadmap #21).
-- Add every new tenant table to the policy below, with its filter and both block predicates:
-- tests/Complice.Tests/TenantIsolationTests.cs fails when a table with a TenantId column is missing.
--
-- The operator connection (SqlConnectionFactory.OpenForOperatorAsync, used only by the admin page behind the
-- operator check, AD-23) sets SESSION_CONTEXT(N'Operator') = 1, read-only, and sees every tenant.
-- In SSMS, to see a tenant's rows:  EXEC sp_set_session_context N'TenantId', 1;
CREATE FUNCTION [security].[fn_TenantFilter] (@TenantId INT)
RETURNS TABLE
WITH SCHEMABINDING
AS
RETURN
    SELECT 1 AS [Allowed]
    WHERE @TenantId = CAST(SESSION_CONTEXT(N'TenantId') AS INT)
       OR CAST(SESSION_CONTEXT(N'Operator') AS INT) = 1;
GO

-- Writes: a tenant connection writes only its own tenant's rows. Connections with no tenant (sign-up, Stripe events,
-- reminders, account closure, the operator) are the app's own work and are not limited here; their procedures name
-- the tenant themselves.
CREATE FUNCTION [security].[fn_TenantWrite] (@TenantId INT)
RETURNS TABLE
WITH SCHEMABINDING
AS
RETURN
    SELECT 1 AS [Allowed]
    WHERE SESSION_CONTEXT(N'TenantId') IS NULL
       OR @TenantId = CAST(SESSION_CONTEXT(N'TenantId') AS INT);
GO

CREATE SECURITY POLICY [security].[TenantIsolation]
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[Tenant],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[Tenant] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[Tenant] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[TenantProfileAnswer],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[TenantProfileAnswer] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[TenantProfileAnswer] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[ObligationEvidence],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[ObligationEvidence] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[ObligationEvidence] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[AdoptedPolicy],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[AdoptedPolicy] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[AdoptedPolicy] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[Employee],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[Employee] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[Employee] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[Acknowledgment],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[Acknowledgment] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[Acknowledgment] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[PaperSignature],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[PaperSignature] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[PaperSignature] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[TrainingRecord],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[TrainingRecord] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[TrainingRecord] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[PosterRecord],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[PosterRecord] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[PosterRecord] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[NewHireStep],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[NewHireStep] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[NewHireStep] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [billing].[Subscription],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [billing].[Subscription] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [billing].[Subscription] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [billing].[PolicyPurchase],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [billing].[PolicyPurchase] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [billing].[PolicyPurchase] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [billing].[PurchaseAcceptance],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [billing].[PurchaseAcceptance] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [billing].[PurchaseAcceptance] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [auth].[TermsAcceptance],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [auth].[TermsAcceptance] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [auth].[TermsAcceptance] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[ComplaintCase],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[ComplaintCase] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[ComplaintCase] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[PrivacyIncident],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[PrivacyIncident] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[PrivacyIncident] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[PrivacyRequest],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[PrivacyRequest] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[PrivacyRequest] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[OwnPolicy],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[OwnPolicy] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[OwnPolicy] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[OwnPolicyDraft],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[OwnPolicyDraft] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[OwnPolicyDraft] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[PolicyDraft],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[PolicyDraft] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[PolicyDraft] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[Contract],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[Contract] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[Contract] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[ContractSigner],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[ContractSigner] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[ContractSigner] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[ContractInitial],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[ContractInitial] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[ContractInitial] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[ContractSignature],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[ContractSignature] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[ContractSignature] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[KeyPerson],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[KeyPerson] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[KeyPerson] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[Contractor],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[Contractor] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[Contractor] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[ContractorDocument],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[ContractorDocument] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[ContractorDocument] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[OwnTraining],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[OwnTraining] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[OwnTraining] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[OwnTrainingVersion],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[OwnTrainingVersion] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[OwnTrainingVersion] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[TrainingAssignment],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[TrainingAssignment] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[TrainingAssignment] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[TrainingCompletion],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[TrainingCompletion] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[TrainingCompletion] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[ActivityLog],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[ActivityLog] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[ActivityLog] AFTER UPDATE,
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[JobPosting],
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[JobPosting] AFTER INSERT,
    ADD BLOCK PREDICATE [security].[fn_TenantWrite]([TenantId]) ON [tenant].[JobPosting] AFTER UPDATE
WITH (STATE = ON);
