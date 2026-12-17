-- The page "Signatures by person" (roadmap #87): who still has policies to sign (tenant.fn_PendingSignatures).
-- Result 1: one row per active employee with something pending: name, email (NULL: none), language, how many policies,
-- when Complice last emailed them a signing link (LastEmailedUtc: 'email', 'reminder', 'renew', or a link emailed
-- before #87), when a link was last emailed at the owner's request (LastRequestedUtc: 'email' or before #87), when the owner
-- was last shown a link for them (LastShownUtc), and how many automatic reminders went
-- out for the latest link emailed at the owner's request (Reminders; slice G) and when the last one went (LastRemindedUtc),
-- and when the newest of their pending policies was adopted (NewestPolicyUtc; QA pre-pilot M-01: adopted after their
-- last email means that email did not have it, so sending again is not a duplicate).
-- Result 2: the pending policies of each person, in the list's order (template SortOrder, then own policies).
-- Run on a connection for the business.
CREATE PROCEDURE [tenant].[PendingSignature_ByPerson]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Pending TABLE ([EmployeeId] INT, [AdoptedPolicyId] INT, PRIMARY KEY ([EmployeeId], [AdoptedPolicyId]));
    INSERT INTO @Pending SELECT [EmployeeId], [AdoptedPolicyId] FROM [tenant].[fn_PendingSignatures](@TenantId);

    DECLARE @Links TABLE ([EmployeeId] INT PRIMARY KEY, [LastEmailedUtc] DATETIME2(0), [LastOwnerEmailUtc] DATETIME2(0), [LastShownUtc] DATETIME2(0));
    INSERT INTO @Links
    SELECT s.[EmployeeId],
           MAX(CASE WHEN s.[Channel] IN ('email', 'reminder', 'renew') OR (s.[Channel] IS NULL AND s.[IsShownLink] = 0) THEN s.[CreatedUtc] END),
           MAX(CASE WHEN s.[Channel] = 'email' OR (s.[Channel] IS NULL AND s.[IsShownLink] = 0) THEN s.[CreatedUtc] END),
           MAX(CASE WHEN s.[Channel] = 'shown' OR (s.[Channel] IS NULL AND s.[IsShownLink] = 1) THEN s.[CreatedUtc] END)
    FROM [auth].[SigningToken] s
    WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] IN (SELECT [EmployeeId] FROM @Pending)
    GROUP BY s.[EmployeeId];

    SELECT e.[EmployeeId], e.[FullName], e.[Email], e.[PreferredCulture],
           (SELECT COUNT(*) FROM @Pending p WHERE p.[EmployeeId] = e.[EmployeeId]) AS [Pending],
           l.[LastEmailedUtc], l.[LastShownUtc], l.[LastOwnerEmailUtc] AS [LastRequestedUtc],
           r.[Reminders], r.[LastRemindedUtc],
           (SELECT MAX(a.[AdoptedUtc]) FROM @Pending p
            JOIN [tenant].[AdoptedPolicy] a ON a.[TenantId] = @TenantId AND a.[AdoptedPolicyId] = p.[AdoptedPolicyId]
            WHERE p.[EmployeeId] = e.[EmployeeId]) AS [NewestPolicyUtc]
    FROM [tenant].[Employee] e
    LEFT JOIN @Links l ON l.[EmployeeId] = e.[EmployeeId]
    -- The reminders of the latest link emailed at the owner's request (a new request starts the count again).
    OUTER APPLY (SELECT COUNT(*) AS [Reminders], MAX(r.[CreatedUtc]) AS [LastRemindedUtc]
                 FROM [auth].[SigningToken] r
                 WHERE r.[ReminderOfTokenId] = (SELECT TOP (1) s.[SigningTokenId] FROM [auth].[SigningToken] s
                                                WHERE s.[TenantId] = @TenantId AND s.[EmployeeId] = e.[EmployeeId] AND s.[Channel] = 'email'
                                                ORDER BY s.[CreatedUtc] DESC, s.[SigningTokenId] DESC)) r
    WHERE e.[TenantId] = @TenantId AND e.[IsArchived] = 0
      AND EXISTS (SELECT 1 FROM @Pending p WHERE p.[EmployeeId] = e.[EmployeeId])
    ORDER BY e.[FullName], e.[EmployeeId];

    SELECT p.[EmployeeId], p.[AdoptedPolicyId],
           COALESCE(t.[TitleEn], a.[TitleEn], a.[TitleFr]) AS [TitleEn],
           COALESCE(t.[TitleFr], a.[TitleFr], a.[TitleEn]) AS [TitleFr]
    FROM @Pending p
    JOIN [tenant].[AdoptedPolicy] a ON a.[TenantId] = @TenantId AND a.[AdoptedPolicyId] = p.[AdoptedPolicyId]
    LEFT JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = a.[TemplateVersionId]
    LEFT JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
    ORDER BY p.[EmployeeId], CASE WHEN t.[SortOrder] IS NULL THEN 1 ELSE 0 END, t.[SortOrder], a.[OwnPolicyId], a.[AdoptedPolicyId];
END;
