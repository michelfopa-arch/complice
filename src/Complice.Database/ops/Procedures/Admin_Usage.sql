-- The admin page's usage table (roadmap #19): each event and detail, counted today, over 7 days, 30 days and in all.
-- Days are Eastern time (rules.fn_Today); "7 days" includes today.
CREATE PROCEDURE [ops].[Admin_Usage]
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today DATE = [rules].[fn_Today]();

    SELECT [EventCode], [Detail],
           SUM(CASE WHEN [Day] = @Today THEN [Count] ELSE 0 END) AS [Today],
           SUM(CASE WHEN [Day] > DATEADD(DAY, -7, @Today) THEN [Count] ELSE 0 END) AS [Last7],
           SUM(CASE WHEN [Day] > DATEADD(DAY, -30, @Today) THEN [Count] ELSE 0 END) AS [Last30],
           SUM([Count]) AS [Total]
    FROM [ops].[UsageDaily]
    GROUP BY [EventCode], [Detail]
    ORDER BY [EventCode], [Detail];
END;
