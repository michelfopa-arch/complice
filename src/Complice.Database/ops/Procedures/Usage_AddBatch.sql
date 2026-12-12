-- Adds counts the web app gathered in memory (tool use), about once a minute.
-- @ItemsJson: [{"day":"2027-01-15","j":"ON","e":"tool.used","d":"holiday_pay","n":3}, ...]
CREATE PROCEDURE [ops].[Usage_AddBatch]
    @ItemsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Items TABLE ([Day] DATE, [JurisdictionCode] CHAR(2), [EventCode] VARCHAR(40), [Detail] VARCHAR(60), [Count] INT,
                          PRIMARY KEY ([Day], [JurisdictionCode], [EventCode], [Detail]));
    INSERT INTO @Items
    SELECT [day], [j], [e], ISNULL([d], ''), SUM([n])
    FROM OPENJSON(@ItemsJson) WITH ([day] DATE '$.day', [j] CHAR(2) '$.j', [e] VARCHAR(40) '$.e', [d] VARCHAR(60) '$.d', [n] INT '$.n')
    WHERE [day] IS NOT NULL AND [j] IS NOT NULL AND [e] IS NOT NULL AND [n] > 0
    GROUP BY [day], [j], [e], ISNULL([d], '');

    BEGIN TRANSACTION;

    UPDATE u WITH (UPDLOCK, HOLDLOCK)
    SET [Count] = u.[Count] + i.[Count]
    FROM [ops].[UsageDaily] u
    JOIN @Items i ON i.[Day] = u.[Day] AND i.[JurisdictionCode] = u.[JurisdictionCode] AND i.[EventCode] = u.[EventCode] AND i.[Detail] = u.[Detail];

    INSERT INTO [ops].[UsageDaily] ([Day], [JurisdictionCode], [EventCode], [Detail], [Count])
    SELECT i.[Day], i.[JurisdictionCode], i.[EventCode], i.[Detail], i.[Count]
    FROM @Items i
    WHERE NOT EXISTS (SELECT 1 FROM [ops].[UsageDaily] u
                      WHERE u.[Day] = i.[Day] AND u.[JurisdictionCode] = i.[JurisdictionCode] AND u.[EventCode] = i.[EventCode] AND u.[Detail] = i.[Detail]);

    COMMIT TRANSACTION;
END;
