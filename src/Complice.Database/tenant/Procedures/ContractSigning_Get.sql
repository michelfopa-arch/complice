-- Everything about one person's copy of a contract (roadmap #102), for the signing page, the countersignature and the
-- signed copy. Run on a connection for the business. No row in result 1 for another business's copy.
-- Result 1: the copy, the contract (original file and fingerprint), the person and the business.
-- Result 2: the pages initialled, by each party, in order.
-- Result 3: the signatures (at most one per party), with who signed for the employer, how the person's link reached
-- them, and the journal entry that recorded each one.
CREATE PROCEDURE [tenant].[ContractSigning_Get]
    @TenantId         INT,
    @ContractSignerId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT s.[ContractSignerId], s.[ContractId], s.[EmployeeId], s.[SignedFileKey], s.[SignedFileHash], s.[CompletedUtc],
           c.[Title], c.[Description], c.[FileKey], c.[FileName], c.[FileSize], c.[PageCount], c.[FileHash], c.[CreatedUtc],
           c.[ArchivedUtc],
           e.[FullName], e.[Email], e.[PreferredCulture], e.[IsArchived] AS [EmployeeArchived],
           tn.[LegalName], tn.[JurisdictionCode], tn.[LogoFileKey], tn.[LogoContentType]
    FROM [tenant].[ContractSigner] s
    JOIN [tenant].[Contract] c ON c.[ContractId] = s.[ContractId] AND c.[TenantId] = @TenantId
    JOIN [tenant].[Employee] e ON e.[EmployeeId] = s.[EmployeeId] AND e.[TenantId] = @TenantId
    JOIN [tenant].[Tenant] tn ON tn.[TenantId] = @TenantId
    WHERE s.[TenantId] = @TenantId AND s.[ContractSignerId] = @ContractSignerId;

    SELECT i.[ContractInitialId], i.[Party], i.[PageNumber], i.[InitialledUtc], i.[Method], i.[InitialsText], i.[MarkFileKey], i.[MarkHash]
    FROM [tenant].[ContractInitial] i
    WHERE i.[TenantId] = @TenantId AND i.[ContractSignerId] = @ContractSignerId
    ORDER BY i.[Party], i.[PageNumber];

    SELECT g.[ContractSignatureId], g.[Party], g.[SignedUtc], g.[TypedName], g.[NameEntry], g.[Culture], g.[DocumentHash], g.[Method],
           g.[MarkFileKey], g.[MarkHash], g.[IpAddress], g.[UserAgent],
           u.[DisplayName] AS [UserName], u.[Email] AS [UserEmail],
           t.[Channel] AS [LinkChannel], t.[SentTo] AS [LinkSentTo], t.[CreatedUtc] AS [LinkCreatedUtc],
           j.[Seq] AS [JournalSeq], j.[EntryHash] AS [JournalEntryHash]
    FROM [tenant].[ContractSignature] g
    LEFT JOIN [auth].[AppUser] u ON u.[UserId] = g.[UserId]
    LEFT JOIN [auth].[ContractToken] t ON t.[ContractTokenId] = g.[ContractTokenId] AND t.[TenantId] = @TenantId
    OUTER APPLY (SELECT TOP (1) a.[Seq], a.[EntryHash] FROM [tenant].[ActivityLog] a
                 WHERE a.[TenantId] = @TenantId AND a.[Action] IN ('contract.signed', 'contract.countersigned')
                   AND a.[RecordId] = g.[ContractSignatureId]
                 ORDER BY a.[Seq]) j
    WHERE g.[TenantId] = @TenantId AND g.[ContractSignerId] = @ContractSignerId
    ORDER BY CASE g.[Party] WHEN 'employee' THEN 0 ELSE 1 END;
END;
