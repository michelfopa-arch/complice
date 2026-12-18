-- Businesses for the admin page, newest first, optionally filtered by name or a user's email (roadmap #17).
-- Without the test businesses (roadmap #116), which the page shows apart (ops.Admin_TestBusiness_Get).
-- Reads every business: call it on the operator connection (AD-23).
CREATE PROCEDURE [ops].[Admin_Businesses]
    @Search NVARCHAR(100) = NULL,
    @Top    INT = 100
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @Like NVARCHAR(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
        ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    SELECT TOP (@Top)
        t.[TenantId], t.[LegalName], t.[JurisdictionCode], t.[CreatedUtc],
        a.[Access], a.[TrialEndsUtc], s.[PlanCode], s.[Status] AS [SubscriptionStatus],
        (SELECT TOP (1) u.[Email] FROM [auth].[AppUser] u WHERE u.[TenantId] = t.[TenantId] AND u.[Role] = 'owner') AS [OwnerEmail],
        (SELECT COUNT(*) FROM [auth].[AppUser] u WHERE u.[TenantId] = t.[TenantId]) AS [Users],
        (SELECT COUNT(*) FROM [tenant].[Employee] e WHERE e.[TenantId] = t.[TenantId] AND e.[IsArchived] = 0) AS [Employees],
        (SELECT MAX(u.[LastSignInUtc]) FROM [auth].[AppUser] u WHERE u.[TenantId] = t.[TenantId]) AS [LastSignInUtc],
        c.[ClosedUtc]
    FROM [tenant].[Tenant] t
    CROSS APPLY [billing].[fn_Access](t.[TenantId], @Now) a
    LEFT JOIN [billing].[Subscription] s ON s.[TenantId] = t.[TenantId]
    LEFT JOIN [ops].[TenantClosure] c ON c.[TenantId] = t.[TenantId]
    WHERE t.[IsTest] = 0
      AND (@Like IS NULL
       OR t.[LegalName] LIKE @Like
       OR EXISTS (SELECT 1 FROM [auth].[AppUser] u WHERE u.[TenantId] = t.[TenantId] AND u.[Email] LIKE @Like))
    ORDER BY t.[CreatedUtc] DESC, t.[TenantId] DESC;
END;
