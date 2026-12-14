-- The account whose sign-in email is a support message's sender (roadmap #80), or no row. Reads only auth.AppUser,
-- so it works without a tenant in the session; the support worker then reads that one business on its own tenant
-- connection, never anyone else's.
CREATE PROCEDURE [ops].[SupportTicket_MatchSender]
    @Email NVARCHAR(256)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) u.[UserId], u.[TenantId], u.[PreferredCulture]
    FROM [auth].[AppUser] u
    WHERE u.[Email] = LTRIM(RTRIM(@Email)) AND u.[DeletedUtc] IS NULL;
END;
