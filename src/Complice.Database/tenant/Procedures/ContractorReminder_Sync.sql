-- Keeps ops.ContractorReminder in step with one subcontractor's documents (roadmap #101), inside the caller's
-- transaction: a row for each document not removed that has an expiry date, none for removed ones, and IsCurrent = 1
-- only for the latest document of each kind (ObtainedOn, then the id) while the subcontractor is listed.
-- A reminder already sent keeps its SentUtc, so it never goes twice.
CREATE PROCEDURE [tenant].[ContractorReminder_Sync]
    @TenantId        INT,
    @ContractorId INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Docs TABLE ([ContractorDocumentId] INT PRIMARY KEY, [ExpiresOn] DATE NULL, [IsCurrent] BIT, [IsLive] BIT);
    INSERT INTO @Docs
    SELECT d.[ContractorDocumentId], d.[ExpiresOn],
           CASE WHEN d.[RemovedUtc] IS NULL AND s.[RemovedUtc] IS NULL
                     AND ROW_NUMBER() OVER (PARTITION BY d.[DocTypeCode], CASE WHEN d.[RemovedUtc] IS NULL THEN 0 ELSE 1 END
                                            ORDER BY d.[ObtainedOn] DESC, d.[ContractorDocumentId] DESC) = 1
                THEN 1 ELSE 0 END,
           CASE WHEN d.[RemovedUtc] IS NULL AND d.[ExpiresOn] IS NOT NULL THEN 1 ELSE 0 END
    FROM [tenant].[ContractorDocument] d
    JOIN [tenant].[Contractor] s ON s.[TenantId] = d.[TenantId] AND s.[ContractorId] = d.[ContractorId]
    WHERE d.[TenantId] = @TenantId AND d.[ContractorId] = @ContractorId;

    DELETE r FROM [ops].[ContractorReminder] r
    JOIN @Docs d ON d.[ContractorDocumentId] = r.[ContractorDocumentId]
    WHERE d.[IsLive] = 0;

    UPDATE r SET [IsCurrent] = d.[IsCurrent], [ExpiresOn] = d.[ExpiresOn]
    FROM [ops].[ContractorReminder] r
    JOIN @Docs d ON d.[ContractorDocumentId] = r.[ContractorDocumentId]
    WHERE d.[IsLive] = 1;

    INSERT INTO [ops].[ContractorReminder] ([ContractorDocumentId], [TenantId], [ExpiresOn], [IsCurrent])
    SELECT d.[ContractorDocumentId], @TenantId, d.[ExpiresOn], d.[IsCurrent]
    FROM @Docs d
    WHERE d.[IsLive] = 1
      AND NOT EXISTS (SELECT 1 FROM [ops].[ContractorReminder] r WHERE r.[ContractorDocumentId] = d.[ContractorDocumentId]);
END;
