-- The automatic reminders to staff that are due (roadmap #87, slice G). Reads only auth.SigningToken, which holds no
-- names or addresses, so it works without a tenant in the session; tenant.StaffReminder_Send then rechecks
-- everything on a connection for each business (reminders on, a paid plan, the person active, with an email address
-- and something still to sign).
-- For each person, the latest link Complice emailed at the owner's request (Channel 'email'): unused and unexpired,
-- and no reminder of it used (the person finished through a reminder). Reminder 1 is due 3 days after that link,
-- reminder 2 7 days after it (and at least 2 days after reminder 1). Never a third: a new emailed link starts again.
-- Links emailed before this feature shipped get none (@FirstLinkUtc), so nobody is reminded of an old request.
-- The app sends only on weekdays between 9:00 and 17:00, Toronto time (StaffReminderSchedule).
-- Returns TenantId, EmployeeId, SigningTokenId (the emailed link) and ReminderNumber (1 or 2).
CREATE PROCEDURE [ops].[StaffReminder_ListDue]
    @Now DATETIME2(0) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Now = COALESCE(@Now, SYSUTCDATETIME());
    DECLARE @FirstLinkUtc DATETIME2(0) = '2026-12-15T05:00:00';   -- midnight in Toronto, the day slice G was built

    WITH [Latest] AS
    (
        SELECT s.[SigningTokenId], s.[TenantId], s.[EmployeeId], s.[CreatedUtc], s.[UsedUtc], s.[ExpiresUtc],
               ROW_NUMBER() OVER (PARTITION BY s.[TenantId], s.[EmployeeId] ORDER BY s.[CreatedUtc] DESC, s.[SigningTokenId] DESC) AS [Rank]
        FROM [auth].[SigningToken] s
        WHERE s.[Channel] = 'email' AND s.[CreatedUtc] >= @FirstLinkUtc
    ),
    [Due] AS
    (
        SELECT l.[TenantId], l.[EmployeeId], l.[SigningTokenId], l.[CreatedUtc],
               r.[Sent], r.[LastSentUtc], r.[Used]
        FROM [Latest] l
        CROSS APPLY (SELECT COUNT(*) AS [Sent], MAX(x.[CreatedUtc]) AS [LastSentUtc],
                            COUNT(x.[UsedUtc]) AS [Used]
                     FROM [auth].[SigningToken] x WHERE x.[ReminderOfTokenId] = l.[SigningTokenId]) r
        WHERE l.[Rank] = 1 AND l.[UsedUtc] IS NULL AND l.[ExpiresUtc] > @Now
    )
    SELECT [TenantId], [EmployeeId], [SigningTokenId], [Sent] + 1 AS [ReminderNumber]
    FROM [Due]
    WHERE [Used] = 0
      AND (([Sent] = 0 AND [CreatedUtc] <= DATEADD(DAY, -3, @Now))
        OR ([Sent] = 1 AND [CreatedUtc] <= DATEADD(DAY, -7, @Now) AND [LastSentUtc] <= DATEADD(DAY, -2, @Now)))
    ORDER BY [TenantId], [EmployeeId];
END;
