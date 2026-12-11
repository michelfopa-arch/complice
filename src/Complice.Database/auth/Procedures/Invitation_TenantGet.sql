-- The business an invitation link is for, before anyone is signed in: the caller then opens a connection
-- for that business (Row-Level Security) to read or accept it. No row when the token does not exist.
CREATE PROCEDURE [auth].[Invitation_TenantGet]
    @TokenHash BINARY(32)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [TenantId] FROM [auth].[Invitation] WHERE [TokenHash] = @TokenHash;
END;
