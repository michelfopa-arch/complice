-- The admin page's counts (roadmap #17). Reads every business: call it on the operator connection (AD-23).
CREATE PROCEDURE [ops].[Admin_Overview]
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    WITH [Live] AS (
        SELECT t.[TenantId], t.[CreatedUtc], a.[Access]
        FROM [tenant].[Tenant] t
        CROSS APPLY [billing].[fn_Access](t.[TenantId], @Now) a
        WHERE NOT EXISTS (SELECT 1 FROM [ops].[TenantClosure] c WHERE c.[TenantId] = t.[TenantId])
    )
    SELECT
        (SELECT COUNT(*) FROM [Live]) AS [Businesses],
        (SELECT COUNT(*) FROM [Live] WHERE [Access] = 'paid') AS [Paid],
        (SELECT COUNT(*) FROM [Live] WHERE [Access] = 'trial') AS [Trial],
        (SELECT COUNT(*) FROM [Live] WHERE [Access] = 'free') AS [Free],
        (SELECT COUNT(*) FROM [Live] WHERE [CreatedUtc] > DATEADD(DAY, -7, @Now)) AS [NewThisWeek],
        (SELECT COUNT(*) FROM [ops].[TenantClosure] WHERE [PurgedUtc] IS NULL) AS [Closing],
        (SELECT COUNT(*) FROM [auth].[AppUser] WHERE [DeletedUtc] IS NULL) AS [Users],
        (SELECT COUNT(*) FROM [ops].[EmailOutbox] WHERE [Status] = 'F') AS [FailedEmails],
        (SELECT COUNT(*) FROM [ops].[EmailOutbox] WHERE [Status] IN ('P', 'C')) AS [WaitingEmails],
        (SELECT COUNT(*) FROM [ops].[ContactMessage] WHERE [Status] = 'N') AS [NewMessages],
        (SELECT COUNT(*) FROM [ops].[QuestionSuggestion] WHERE [Status] = 'N') AS [NewSuggestions],
        (SELECT COUNT(*) FROM [news].[Subscriber] WHERE [Status] = 'C') AS [Subscribers];
END;
