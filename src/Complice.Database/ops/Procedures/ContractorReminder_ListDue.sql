-- Businesses with a subcontractor document to remind (roadmap #101): the latest document of its kind, expiring within
-- 14 days and not yet expired, whose reminder was not recorded. Reads only ops.ContractorReminder, which holds no
-- names, so it works without a business in the session; tenant.ContractorReminder_Next rechecks on a tenant connection.
CREATE PROCEDURE [ops].[ContractorReminder_ListDue]
    @Today DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Today = COALESCE(@Today, [rules].[fn_Today]());

    SELECT DISTINCT [TenantId]
    FROM [ops].[ContractorReminder]
    WHERE [SentUtc] IS NULL AND [IsCurrent] = 1 AND [ExpiresOn] > @Today AND [ExpiresOn] <= DATEADD(DAY, 14, @Today)
    ORDER BY [TenantId];
END;
