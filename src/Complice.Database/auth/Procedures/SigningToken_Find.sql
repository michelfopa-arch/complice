-- Looks up a signing link by the hash of its token, before the business is known.
-- Status: ok, used or expired. No row when the token does not exist.
CREATE PROCEDURE [auth].[SigningToken_Find]
    @TokenHash BINARY(32)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [TenantId], [EmployeeId], [AdoptedPolicyId], [UsedUtc],
           CASE WHEN [UsedUtc] IS NOT NULL THEN 'used'
                WHEN [ExpiresUtc] <= SYSUTCDATETIME() THEN 'expired'
                ELSE 'ok' END AS [Status]
    FROM [auth].[SigningToken]
    WHERE [TokenHash] = @TokenHash;
END;
