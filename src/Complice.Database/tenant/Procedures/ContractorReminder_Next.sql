-- What one business's subcontractor reminder says (roadmap #101), on a connection for that tenant.
-- Result 1: the business (no row when it is archived): JurisdictionCode, LegalName, PreferredCulture, RemindersEnabled
--           (0 for a test business, roadmap #116: nothing is emailed).
-- Result 2: the documents due, with Notice: 'expiring' (expiring within 14 days and not yet expired, reminder not
--           recorded) or 'expired' (expired today or up to 2 days ago, final notice not recorded). Only the latest
--           document of its kind (of its name for 'other') for a listed subcontractor: a newer one recorded in the
--           meantime means no notice. With the subcontractor's name, soonest first.
CREATE PROCEDURE [tenant].[ContractorReminder_Next]
    @TenantId INT,
    @Today    DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Today = COALESCE(@Today, [rules].[fn_Today]());

    SELECT [JurisdictionCode], [LegalName], [PreferredCulture],
           CASE WHEN [IsTest] = 1 THEN CAST(0 AS BIT) ELSE [RemindersEnabled] END AS [RemindersEnabled]
    FROM [tenant].[Tenant]
    WHERE [TenantId] = @TenantId AND [IsArchived] = 0;

    SELECT d.[ContractorDocumentId], s.[Name] AS [ContractorName], d.[DocTypeCode], d.[Label], d.[ObtainedOn], d.[ExpiresOn],
           CASE WHEN r.[ExpiresOn] > @Today THEN 'expiring' ELSE 'expired' END AS [Notice]
    FROM [ops].[ContractorReminder] r
    JOIN [tenant].[ContractorDocument] d ON d.[TenantId] = @TenantId AND d.[ContractorDocumentId] = r.[ContractorDocumentId]
    JOIN [tenant].[Contractor] s ON s.[TenantId] = d.[TenantId] AND s.[ContractorId] = d.[ContractorId]
    WHERE r.[TenantId] = @TenantId AND r.[IsCurrent] = 1
      AND ((r.[SentUtc] IS NULL AND r.[ExpiresOn] > @Today AND r.[ExpiresOn] <= DATEADD(DAY, 14, @Today))
        OR (r.[ExpiredSentUtc] IS NULL AND r.[ExpiresOn] <= @Today AND r.[ExpiresOn] > DATEADD(DAY, -3, @Today)))
      AND d.[RemovedUtc] IS NULL AND s.[RemovedUtc] IS NULL
    ORDER BY d.[ExpiresOn], s.[Name], d.[ContractorDocumentId];
END;
