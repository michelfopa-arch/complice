-- One contract of this business (roadmap #102), with where its original file is kept. No row for another business's.
CREATE PROCEDURE [tenant].[Contract_Get]
    @TenantId   INT,
    @ContractId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT c.[ContractId], c.[Title], c.[Description], c.[FileKey], c.[FileName], c.[FileSize], c.[PageCount], c.[FileHash],
           c.[CreatedUtc], c.[ArchivedUtc], u.[DisplayName] AS [CreatedBy]
    FROM [tenant].[Contract] c
    LEFT JOIN [auth].[AppUser] u ON u.[UserId] = c.[CreatedByUserId]
    WHERE c.[TenantId] = @TenantId AND c.[ContractId] = @ContractId;
END;
