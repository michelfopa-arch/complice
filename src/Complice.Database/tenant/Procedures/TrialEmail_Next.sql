-- The trial email due now for a business (roadmap #50), on a connection for that tenant. No row when none is due:
-- only a business on its trial (billing.fn_Access), not a test business (roadmap #116), not one an accountant manages (they hear from the accountant).
--   ending   from 2 days before the trial ends;
--   day7     from day 7, unless the ending email is already due (it says more);
--   welcome  in the first 2 days.
-- Returns EmailCode, TrialEndsUtc and the business's JurisdictionCode, LegalName and PreferredCulture.
CREATE PROCEDURE [tenant].[TrialEmail_Next]
    @TenantId INT,
    @Now      DATETIME2(0) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Now = COALESCE(@Now, SYSUTCDATETIME());

    SELECT TOP (1) d.[EmailCode], a.[TrialEndsUtc], t.[JurisdictionCode], t.[LegalName], t.[PreferredCulture]
    FROM [tenant].[Tenant] t
    CROSS APPLY [billing].[fn_Access](t.[TenantId], @Now) a
    CROSS APPLY (VALUES
        ('ending', 1, CASE WHEN @Now >= DATEADD(DAY, -2, a.[TrialEndsUtc]) THEN 1 ELSE 0 END),
        ('day7', 2, CASE WHEN @Now >= DATEADD(DAY, 7, t.[CreatedUtc]) AND @Now < DATEADD(DAY, -2, a.[TrialEndsUtc]) THEN 1 ELSE 0 END),
        ('welcome', 3, CASE WHEN @Now < DATEADD(DAY, 2, t.[CreatedUtc]) THEN 1 ELSE 0 END)
    ) d ([EmailCode], [Priority], [IsDue])
    WHERE t.[TenantId] = @TenantId AND t.[IsArchived] = 0 AND t.[IsTest] = 0 AND a.[Access] = 'trial' AND d.[IsDue] = 1
      AND NOT EXISTS (SELECT 1 FROM [ops].[TrialEmail] e WHERE e.[TenantId] = t.[TenantId] AND e.[EmailCode] = d.[EmailCode])
      AND NOT EXISTS (SELECT 1 FROM [auth].[PracticeClient] pc WHERE pc.[TenantId] = t.[TenantId] AND pc.[RemovedUtc] IS NULL)
    ORDER BY d.[Priority];
END;
