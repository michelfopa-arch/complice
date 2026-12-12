-- Records logged errors (roadmap #19), sent by the web app in batches. Each kind of error (Fingerprint) has one row:
-- a new occurrence adds to its count and keeps the latest stack trace and page.
-- @ItemsJson: [{"f":"<64 hex>","s":"source","x":"exception type","m":"message","d":"stack","p":"/path","n":2,"at":"2027-01-15T10:00:00"}]
CREATE PROCEDURE [ops].[AppError_Record]
    @ItemsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Items TABLE ([Fingerprint] BINARY(32) PRIMARY KEY, [Source] NVARCHAR(200), [ExceptionType] NVARCHAR(200),
                          [Message] NVARCHAR(1000), [Detail] NVARCHAR(4000), [RequestPath] NVARCHAR(400), [Count] INT, [SeenUtc] DATETIME2(0));
    INSERT INTO @Items
    SELECT CONVERT(BINARY(32), [f], 2), MAX(LEFT([s], 200)), MAX(LEFT([x], 200)), MAX(LEFT([m], 1000)), MAX(LEFT([d], 4000)),
           MAX(LEFT([p], 400)), SUM(ISNULL([n], 1)), MAX(ISNULL([at], SYSUTCDATETIME()))
    FROM OPENJSON(@ItemsJson) WITH ([f] CHAR(64) '$.f', [s] NVARCHAR(400) '$.s', [x] NVARCHAR(400) '$.x', [m] NVARCHAR(2000) '$.m',
                                    [d] NVARCHAR(MAX) '$.d', [p] NVARCHAR(800) '$.p', [n] INT '$.n', [at] DATETIME2(0) '$.at')
    WHERE [f] IS NOT NULL AND [s] IS NOT NULL AND [m] IS NOT NULL
    GROUP BY [f];

    BEGIN TRANSACTION;

    UPDATE e WITH (UPDLOCK, HOLDLOCK)
    SET [Count] = e.[Count] + i.[Count],
        [LastSeenUtc] = CASE WHEN i.[SeenUtc] > e.[LastSeenUtc] THEN i.[SeenUtc] ELSE e.[LastSeenUtc] END,
        [Message] = i.[Message],
        [Detail] = ISNULL(i.[Detail], e.[Detail]),
        [RequestPath] = ISNULL(i.[RequestPath], e.[RequestPath])
    FROM [ops].[AppError] e
    JOIN @Items i ON i.[Fingerprint] = e.[Fingerprint];

    INSERT INTO [ops].[AppError] ([Fingerprint], [Source], [ExceptionType], [Message], [Detail], [RequestPath], [Count], [FirstSeenUtc], [LastSeenUtc])
    SELECT i.[Fingerprint], i.[Source], i.[ExceptionType], i.[Message], i.[Detail], i.[RequestPath], i.[Count], i.[SeenUtc], i.[SeenUtc]
    FROM @Items i
    WHERE NOT EXISTS (SELECT 1 FROM [ops].[AppError] e WHERE e.[Fingerprint] = i.[Fingerprint]);

    COMMIT TRANSACTION;
END;
