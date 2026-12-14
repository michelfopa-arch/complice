-- What the operators did from the admin page, newest first (roadmap #56): for now the trial extensions.
-- Reads business names: call it on the operator connection (AD-23).
CREATE PROCEDURE [ops].[Admin_Activity]
    @Top INT = 50
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@Top)
        'trial.extended' AS [ActionCode], x.[CreatedUtc], x.[OperatorEmail], x.[TenantId], t.[LegalName],
        x.[Days], x.[PreviousEndsUtc], x.[TrialEndsUtc]
    FROM [ops].[TrialExtension] x
    LEFT JOIN [tenant].[Tenant] t ON t.[TenantId] = x.[TenantId]
    ORDER BY x.[CreatedUtc] DESC, x.[TrialExtensionId] DESC;
END;
