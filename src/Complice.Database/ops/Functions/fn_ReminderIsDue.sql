-- Whether a business is due for a reminder check at @Now: not checked in the last 20 hours,
-- and no real reminder sent in the last 6 days and 20 hours (so a weekly email does not drift later each week).
-- Test reminders (IsTest = 1) do not count.
CREATE FUNCTION [ops].[fn_ReminderIsDue] (@TenantId INT, @Now DATETIME2(0))
RETURNS TABLE
AS
RETURN
    SELECT 1 AS [IsDue]
    WHERE NOT EXISTS (SELECT 1 FROM [ops].[ReminderLog] l
                      WHERE l.[TenantId] = @TenantId AND l.[IsTest] = 0 AND l.[CheckedUtc] > DATEADD(HOUR, -20, @Now))
      AND NOT EXISTS (SELECT 1 FROM [ops].[ReminderLog] l
                      WHERE l.[TenantId] = @TenantId AND l.[IsTest] = 0 AND l.[EmailsQueued] > 0
                        AND l.[CheckedUtc] > DATEADD(HOUR, -164, @Now));
