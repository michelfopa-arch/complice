-- Looks up a signing link by the hash of its token, before the business is known.
-- Status: ok, used or expired. No row when the token does not exist.
-- AdoptedPolicyId NULL: a per-person link (roadmap #87), for which 'used' means everything was signed.
CREATE PROCEDURE [auth].[SigningToken_Find]
    @TokenHash BINARY(32)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [SigningTokenId], [TenantId], [EmployeeId], [AdoptedPolicyId], [UsedUtc], [ExpiresUtc], [Channel],
           CASE WHEN [UsedUtc] IS NOT NULL THEN 'used'
                WHEN [ExpiresUtc] <= SYSUTCDATETIME() THEN 'expired'
                ELSE 'ok' END AS [Status]
    FROM [auth].[SigningToken]
    WHERE [TokenHash] = @TokenHash;
END;
