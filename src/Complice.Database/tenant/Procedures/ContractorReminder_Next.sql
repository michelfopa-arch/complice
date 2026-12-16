-- What one business's subcontractor reminder says (roadmap #101), on a connection for that tenant.
-- Result 1: the business (no row when it is archived): JurisdictionCode, LegalName, PreferredCulture, RemindersEnabled.
-- Result 2: the documents due: the latest of their kind for a listed subcontractor, expiring within 14 days and not yet
--           expired, reminder not recorded; with the subcontractor's name, soonest first.
CREATE PROCEDURE [tenant].[ContractorReminder_Next]
    @TenantId INT,
    @Today    DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Today = COALESCE(@Today, [rules].[fn_Today]());

    SELECT [JurisdictionCode], [LegalName], [PreferredCulture], [RemindersEnabled]
    FROM [tenant].[Tenant]
    WHERE [TenantId] = @TenantId AND [IsArchived] = 0;

    SELECT d.[ContractorDocumentId], s.[Name] AS [ContractorName], d.[DocTypeCode], d.[ObtainedOn], d.[ExpiresOn]
    FROM [ops].[ContractorReminder] r
    JOIN [tenant].[ContractorDocument] d ON d.[TenantId] = @TenantId AND d.[ContractorDocumentId] = r.[ContractorDocumentId]
    JOIN [tenant].[Contractor] s ON s.[TenantId] = d.[TenantId] AND s.[ContractorId] = d.[ContractorId]
    WHERE r.[TenantId] = @TenantId AND r.[SentUtc] IS NULL AND r.[IsCurrent] = 1
      AND r.[ExpiresOn] > @Today AND r.[ExpiresOn] <= DATEADD(DAY, 14, @Today)
      AND d.[RemovedUtc] IS NULL AND s.[RemovedUtc] IS NULL
    ORDER BY d.[ExpiresOn], s.[Name], d.[ContractorDocumentId];
END;
