-- Businesses that may be due a trial email (roadmap #50): an owner who signed up in the last 15 days, or a business
-- whose trial the operator extended (roadmap #56) and that has not ended more than a day ago; and not every trial
-- email sent yet. Reads only auth and ops tables, so it works without a tenant in the session; which email, if any,
-- is decided per business by tenant.TrialEmail_Next.
CREATE PROCEDURE [ops].[TrialEmail_ListDue]
    @Now DATETIME2(0) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Now = COALESCE(@Now, SYSUTCDATETIME());

    SELECT DISTINCT u.[TenantId]
    FROM [auth].[AppUser] u
    WHERE u.[TenantId] IS NOT NULL AND u.[Role] = 'owner' AND u.[DeletedUtc] IS NULL
      AND (u.[CreatedUtc] > DATEADD(DAY, -15, @Now)
           OR EXISTS (SELECT 1 FROM [ops].[TrialExtension] x
                      WHERE x.[TenantId] = u.[TenantId] AND x.[TrialEndsUtc] > DATEADD(DAY, -1, @Now)))
      AND (SELECT COUNT(*) FROM [ops].[TrialEmail] e WHERE e.[TenantId] = u.[TenantId]) < 3
    ORDER BY u.[TenantId];
END;
