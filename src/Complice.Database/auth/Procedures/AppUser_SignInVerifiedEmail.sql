-- Signs in with an email address that Google or Microsoft has already verified (docs/design/sign-in-providers.md).
-- Same outcome as LoginCode_Verify: the user with that email, created on first sign-in (sign-up and sign-in are the
-- same flow). Only the email is given: no provider id, token or profile is stored.
CREATE PROCEDURE [auth].[AppUser_SignInVerifiedEmail]
    @Email   NVARCHAR(256),
    @Culture CHAR(2)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    IF @Culture IS NULL OR @Culture NOT IN ('en', 'fr') SET @Culture = 'en';

    BEGIN TRANSACTION;

    IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WITH (UPDLOCK, HOLDLOCK) WHERE [Email] = @Email)
        INSERT INTO [auth].[AppUser] ([Email], [PreferredCulture]) VALUES (@Email, @Culture);

    UPDATE [auth].[AppUser] SET [LastSignInUtc] = @Now WHERE [Email] = @Email;

    COMMIT TRANSACTION;

    SELECT f.[UserId], f.[PublicId], f.[Email], f.[DisplayName], f.[TenantId], f.[PreferredCulture], f.[Role], f.[ClientName], f.[HasPractice], f.[SessionVersion]
    FROM [auth].[AppUser] u
    CROSS APPLY [auth].[fn_SignedInUser](u.[UserId]) f
    WHERE u.[Email] = @Email;
END;
