-- Businesses with at least one user that are due for a reminder check (ops.fn_ReminderIsDue).
-- Reads only auth and ops tables, so it works without a tenant in the session.
-- Whether reminders are on is checked per business, on a tenant connection.
CREATE PROCEDURE [ops].[Reminder_ListDue]
    @Now DATETIME2(0) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Now = COALESCE(@Now, SYSUTCDATETIME());

    SELECT DISTINCT u.[TenantId]
    FROM [auth].[AppUser] u
    CROSS APPLY [ops].[fn_ReminderIsDue](u.[TenantId], @Now) d
    WHERE u.[TenantId] IS NOT NULL
    ORDER BY u.[TenantId];
END;
