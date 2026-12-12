-- Reads a usable email-change link, for the confirmation page. No row when it is unknown, used, cancelled or expired.
CREATE PROCEDURE [auth].[EmailChange_Find]
    @TokenHash BINARY(32)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT c.[UserId], u.[Email] AS [OldEmail], c.[NewEmail], c.[Culture]
    FROM [auth].[EmailChange] c
    JOIN [auth].[AppUser] u ON u.[UserId] = c.[UserId]
    WHERE c.[TokenHash] = @TokenHash
      AND c.[ConfirmedUtc] IS NULL AND c.[CancelledUtc] IS NULL
      AND c.[ExpiresUtc] > SYSUTCDATETIME()
      AND u.[DeletedUtc] IS NULL;
END;
