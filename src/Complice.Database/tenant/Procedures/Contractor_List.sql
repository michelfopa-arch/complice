-- A business's subcontractors still listed, by name (result 1), and their documents not removed, latest first
-- (result 2), for the Contractors page, the dashboard and the binder (roadmap #101).
CREATE PROCEDURE [tenant].[Contractor_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [ContractorId], [Name], [ContactEmail], [AccountNumber], [CreatedUtc]
    FROM [tenant].[Contractor]
    WHERE [TenantId] = @TenantId AND [RemovedUtc] IS NULL
    ORDER BY [Name], [ContractorId];

    SELECT d.[ContractorDocumentId], d.[ContractorId], d.[DocTypeCode], d.[Label], d.[ObtainedOn], d.[ExpiresOn], d.[FileName], d.[RecordedUtc]
    FROM [tenant].[ContractorDocument] d
    JOIN [tenant].[Contractor] s ON s.[TenantId] = d.[TenantId] AND s.[ContractorId] = d.[ContractorId]
    WHERE d.[TenantId] = @TenantId AND d.[RemovedUtc] IS NULL AND s.[RemovedUtc] IS NULL
    ORDER BY d.[ContractorId], d.[DocTypeCode], d.[ObtainedOn] DESC, d.[ContractorDocumentId] DESC;
END;
