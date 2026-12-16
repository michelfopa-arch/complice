-- Keeps ops.ContractorReminder in step with one subcontractor's documents (roadmap #101), inside the caller's
-- transaction: a row for each document not removed that has an expiry date, none for removed ones, and IsCurrent = 1
-- only for the latest document of each kind, and of each name for 'other' (ObtainedOn, then the id), while the subcontractor is listed.
-- A reminder already sent keeps its SentUtc, so it never goes twice. A new row for a document already expired gets
-- ExpiredSentUtc at once (no email): the owner entered it after its end date and needs no final notice.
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
                     AND ROW_NUMBER() OVER (PARTITION BY d.[DocTypeCode], d.[Label], CASE WHEN d.[RemovedUtc] IS NULL THEN 0 ELSE 1 END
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

    INSERT INTO [ops].[ContractorReminder] ([ContractorDocumentId], [TenantId], [ExpiresOn], [IsCurrent], [ExpiredSentUtc], [ExpiredEmailsQueued])
    SELECT d.[ContractorDocumentId], @TenantId, d.[ExpiresOn], d.[IsCurrent],
           CASE WHEN d.[ExpiresOn] <= [rules].[fn_Today]() THEN SYSUTCDATETIME() END,
           CASE WHEN d.[ExpiresOn] <= [rules].[fn_Today]() THEN 0 END
    FROM @Docs d
    WHERE d.[IsLive] = 1
      AND NOT EXISTS (SELECT 1 FROM [ops].[ContractorReminder] r WHERE r.[ContractorDocumentId] = d.[ContractorDocumentId]);
END;
