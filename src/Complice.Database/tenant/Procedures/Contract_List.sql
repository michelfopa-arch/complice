-- The business's contracts (roadmap #102), newest first, with how many copies there are, how many every party signed
-- (Completed) and how many wait for the employer's countersignature. Archived ones only with @IncludeArchived = 1.
CREATE PROCEDURE [tenant].[Contract_List]
    @TenantId        INT,
    @IncludeArchived BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT c.[ContractId], c.[Title], c.[Description], c.[FileName], c.[PageCount], c.[FileHash], c.[CreatedUtc], c.[ArchivedUtc],
           (SELECT COUNT(*) FROM [tenant].[ContractSigner] s WHERE s.[TenantId] = @TenantId AND s.[ContractId] = c.[ContractId]) AS [Signers],
           (SELECT COUNT(*) FROM [tenant].[ContractSigner] s
            WHERE s.[TenantId] = @TenantId AND s.[ContractId] = c.[ContractId] AND s.[CompletedUtc] IS NOT NULL) AS [Completed],
           (SELECT COUNT(*) FROM [tenant].[ContractSigner] s
            WHERE s.[TenantId] = @TenantId AND s.[ContractId] = c.[ContractId] AND s.[CompletedUtc] IS NULL
              AND EXISTS (SELECT 1 FROM [tenant].[ContractSignature] g WHERE g.[ContractSignerId] = s.[ContractSignerId] AND g.[Party] = 'employee')
              AND NOT EXISTS (SELECT 1 FROM [tenant].[ContractSignature] g WHERE g.[ContractSignerId] = s.[ContractSignerId] AND g.[Party] = 'employer')) AS [WaitingEmployer]
    FROM [tenant].[Contract] c
    WHERE c.[TenantId] = @TenantId AND (@IncludeArchived = 1 OR c.[ArchivedUtc] IS NULL)
    ORDER BY c.[ContractId] DESC;
END;
