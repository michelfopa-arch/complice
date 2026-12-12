-- Row-Level Security safety net (AD-4).
-- The app sets SESSION_CONTEXT(N'TenantId') when it opens a connection for a signed-in user.
-- Tenant tables only show rows of that tenant, even if a procedure forgets its @TenantId filter.
-- Add every new tenant table to the policy below.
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

CREATE SECURITY POLICY [security].[TenantIsolation]
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[Tenant],
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[TenantProfileAnswer],
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[ObligationEvidence],
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[AdoptedPolicy],
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[Employee],
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[Acknowledgment],
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[TrainingRecord],
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[PosterRecord],
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [tenant].[NewHireStep],
    ADD FILTER PREDICATE [security].[fn_TenantFilter]([TenantId]) ON [billing].[Subscription]
WITH (STATE = ON);
