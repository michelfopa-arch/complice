-- Looks up a contract signing link by the hash of its token (roadmap #102), before the business is known.
-- Status: ok, used (the person signed through it) or expired. No row when the token does not exist.
CREATE PROCEDURE [auth].[ContractToken_Find]
    @TokenHash BINARY(32)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [ContractTokenId], [TenantId], [ContractSignerId], [EmployeeId], [Channel], [SentTo], [CreatedUtc], [ExpiresUtc], [UsedUtc],
           CASE WHEN [UsedUtc] IS NOT NULL THEN 'used'
                WHEN [ExpiresUtc] <= SYSUTCDATETIME() THEN 'expired'
                ELSE 'ok' END AS [Status]
    FROM [auth].[ContractToken]
    WHERE [TokenHash] = @TokenHash;
END;
