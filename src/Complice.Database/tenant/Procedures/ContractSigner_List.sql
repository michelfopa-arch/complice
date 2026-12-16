-- The copies of contracts to sign (roadmap #102): one row per person and contract, with where each party stands.
-- @ContractId: one contract's copies (its page); @EmployeeId: one person's contracts (their page); neither: every
-- copy of the business (the binder). Archived contracts are left out unless @ContractId names one.
CREATE PROCEDURE [tenant].[ContractSigner_List]
    @TenantId   INT,
    @ContractId INT = NULL,
    @EmployeeId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT s.[ContractSignerId], s.[ContractId], c.[Title], c.[PageCount], c.[FileHash], c.[ArchivedUtc] AS [ContractArchivedUtc],
           s.[EmployeeId], e.[FullName], e.[Email], e.[IsArchived] AS [EmployeeArchived], e.[PreferredCulture],
           ee.[SignedUtc] AS [EmployeeSignedUtc], ee.[TypedName] AS [EmployeeTypedName], ee.[Method] AS [EmployeeMethod],
           er.[SignedUtc] AS [EmployerSignedUtc], er.[TypedName] AS [EmployerTypedName], er.[Method] AS [EmployerMethod],
           s.[CompletedUtc], s.[SignedFileHash],
           (SELECT COUNT(*) FROM [tenant].[ContractInitial] i
            WHERE i.[ContractSignerId] = s.[ContractSignerId] AND i.[Party] = 'employee') AS [EmployeeInitialled],
           l.[CreatedUtc] AS [LastLinkUtc], l.[Channel] AS [LastLinkChannel]
    FROM [tenant].[ContractSigner] s
    JOIN [tenant].[Contract] c ON c.[ContractId] = s.[ContractId] AND c.[TenantId] = @TenantId
    JOIN [tenant].[Employee] e ON e.[EmployeeId] = s.[EmployeeId] AND e.[TenantId] = @TenantId
    LEFT JOIN [tenant].[ContractSignature] ee ON ee.[ContractSignerId] = s.[ContractSignerId] AND ee.[Party] = 'employee'
    LEFT JOIN [tenant].[ContractSignature] er ON er.[ContractSignerId] = s.[ContractSignerId] AND er.[Party] = 'employer'
    OUTER APPLY (SELECT TOP (1) t.[CreatedUtc], t.[Channel] FROM [auth].[ContractToken] t
                 WHERE t.[TenantId] = @TenantId AND t.[ContractSignerId] = s.[ContractSignerId]
                 ORDER BY t.[ContractTokenId] DESC) l
    WHERE s.[TenantId] = @TenantId
      AND (@ContractId IS NULL OR s.[ContractId] = @ContractId)
      AND (@EmployeeId IS NULL OR s.[EmployeeId] = @EmployeeId)
      AND (@ContractId IS NOT NULL OR c.[ArchivedUtc] IS NULL)
    ORDER BY c.[ContractId] DESC, e.[FullName], s.[ContractSignerId];
END;
