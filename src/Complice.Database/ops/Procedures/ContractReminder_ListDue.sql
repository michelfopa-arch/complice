-- The automatic reminders to staff about a contract to sign that are due (roadmap #102), with the same rule as the
-- policy links (ops.StaffReminder_ListDue): for each copy, the latest link Complice emailed (Channel 'email'), unused
-- and unexpired, with no reminder of it used; reminder 1 is due 3 days after that link, reminder 2 7 days after it
-- (and at least 2 days after reminder 1); never a third. Reads only auth.ContractToken (no names or addresses);
-- tenant.ContractReminder_Send rechecks everything on a connection for each business.
-- Returns TenantId, ContractSignerId, EmployeeId, ContractTokenId (the emailed link) and ReminderNumber (1 or 2).
CREATE PROCEDURE [ops].[ContractReminder_ListDue]
    @Now DATETIME2(0) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Now = COALESCE(@Now, SYSUTCDATETIME());

    WITH [Latest] AS
    (
        SELECT t.[ContractTokenId], t.[TenantId], t.[ContractSignerId], t.[EmployeeId], t.[CreatedUtc], t.[UsedUtc], t.[ExpiresUtc],
               ROW_NUMBER() OVER (PARTITION BY t.[ContractSignerId] ORDER BY t.[CreatedUtc] DESC, t.[ContractTokenId] DESC) AS [Rank]
        FROM [auth].[ContractToken] t
        WHERE t.[Channel] = 'email'
    ),
    [Due] AS
    (
        SELECT l.[TenantId], l.[ContractSignerId], l.[EmployeeId], l.[ContractTokenId], l.[CreatedUtc], r.[Sent], r.[LastSentUtc], r.[Used]
        FROM [Latest] l
        CROSS APPLY (SELECT COUNT(*) AS [Sent], MAX(x.[CreatedUtc]) AS [LastSentUtc], COUNT(x.[UsedUtc]) AS [Used]
                     FROM [auth].[ContractToken] x WHERE x.[ReminderOfTokenId] = l.[ContractTokenId]) r
        WHERE l.[Rank] = 1 AND l.[UsedUtc] IS NULL AND l.[ExpiresUtc] > @Now
    )
    SELECT [TenantId], [ContractSignerId], [EmployeeId], [ContractTokenId], [Sent] + 1 AS [ReminderNumber]
    FROM [Due]
    WHERE [Used] = 0
      AND (([Sent] = 0 AND [CreatedUtc] <= DATEADD(DAY, -3, @Now))
        OR ([Sent] = 1 AND [CreatedUtc] <= DATEADD(DAY, -7, @Now) AND [LastSentUtc] <= DATEADD(DAY, -2, @Now)))
    ORDER BY [TenantId], [ContractSignerId];
END;
