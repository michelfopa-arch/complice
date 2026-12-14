-- Signs in through the emailed link, after the user pressed "Confirm" on the page.
-- Same outcome as LoginCode_Verify. Errors: 50011 LOGIN_CODE_EXPIRED.
CREATE PROCEDURE [auth].[LoginCode_VerifyLink]
    @LinkTokenHash BINARY(32),
    @MaxAttempts   TINYINT = 5
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @LoginCodeId INT, @Email NVARCHAR(256), @Culture CHAR(2);

    BEGIN TRANSACTION;

    SELECT @LoginCodeId = [LoginCodeId], @Email = [Email], @Culture = [Culture]
    FROM [auth].[LoginCode] WITH (UPDLOCK, ROWLOCK)
    WHERE [LinkTokenHash] = @LinkTokenHash
      AND [ConsumedUtc] IS NULL
      AND [ExpiresUtc] > @Now
      AND [FailedAttempts] < @MaxAttempts;

    IF @LoginCodeId IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50011, N'LOGIN_CODE_EXPIRED', 1;
    END;

    UPDATE [auth].[LoginCode] SET [ConsumedUtc] = @Now WHERE [LoginCodeId] = @LoginCodeId;

    IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WITH (UPDLOCK, HOLDLOCK) WHERE [Email] = @Email)
        INSERT INTO [auth].[AppUser] ([Email], [PreferredCulture]) VALUES (@Email, @Culture);

    UPDATE [auth].[AppUser] SET [LastSignInUtc] = @Now WHERE [Email] = @Email;

    COMMIT TRANSACTION;

    SELECT f.[UserId], f.[PublicId], f.[Email], f.[DisplayName], f.[TenantId], f.[PreferredCulture], f.[Role], f.[ClientName], f.[HasPractice], f.[SessionVersion]
    FROM [auth].[AppUser] u
    CROSS APPLY [auth].[fn_SignedInUser](u.[UserId]) f
    WHERE u.[Email] = @Email;
END;
