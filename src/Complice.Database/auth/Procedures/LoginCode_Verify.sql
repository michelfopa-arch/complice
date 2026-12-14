-- Checks a typed sign-in code. On success: consumes the code, creates the user on first sign-in,
-- and returns the user. A wrong code counts an attempt; after @MaxAttempts the code stops working.
-- After @MaxFailedPerDay wrong codes for the address over 24 hours, typed codes are refused (even a right one) and
-- only the emailed link signs in (LoginCode_VerifyLink), until the oldest of those attempts is 24 hours old.
-- Errors: 50011 LOGIN_CODE_EXPIRED (no usable code), 50012 LOGIN_CODE_INVALID (wrong code),
-- 50013 LOGIN_CODE_LOCKED (too many wrong codes today).
CREATE PROCEDURE [auth].[LoginCode_Verify]
    @Email           NVARCHAR(256),
    @CodeHash        BINARY(32),
    @MaxAttempts     TINYINT = 5,
    @MaxFailedPerDay INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @LoginCodeId INT, @StoredHash BINARY(32), @Culture CHAR(2);

    -- Codes live 10 minutes, so their wrong attempts are counted by when the code was made.
    IF (SELECT COALESCE(SUM(CAST([FailedAttempts] AS INT)), 0) FROM [auth].[LoginCode]
        WHERE [Email] = @Email AND [CreatedUtc] > DATEADD(HOUR, -24, @Now)) >= @MaxFailedPerDay
    BEGIN
        THROW 50013, N'LOGIN_CODE_LOCKED', 1;
    END;

    BEGIN TRANSACTION;

    SELECT TOP (1) @LoginCodeId = [LoginCodeId], @StoredHash = [CodeHash], @Culture = [Culture]
    FROM [auth].[LoginCode] WITH (UPDLOCK, ROWLOCK)
    WHERE [Email] = @Email
      AND [ConsumedUtc] IS NULL
      AND [ExpiresUtc] > @Now
      AND [FailedAttempts] < @MaxAttempts
    ORDER BY [CreatedUtc] DESC, [LoginCodeId] DESC;

    IF @LoginCodeId IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50011, N'LOGIN_CODE_EXPIRED', 1;
    END;

    IF @StoredHash <> @CodeHash
    BEGIN
        UPDATE [auth].[LoginCode] SET [FailedAttempts] += 1 WHERE [LoginCodeId] = @LoginCodeId;
        COMMIT TRANSACTION;
        THROW 50012, N'LOGIN_CODE_INVALID', 1;
    END;

    UPDATE [auth].[LoginCode] SET [ConsumedUtc] = @Now WHERE [LoginCodeId] = @LoginCodeId;

    -- First sign-in creates the user (sign-up and sign-in are the same flow).
    IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WITH (UPDLOCK, HOLDLOCK) WHERE [Email] = @Email)
        INSERT INTO [auth].[AppUser] ([Email], [PreferredCulture]) VALUES (@Email, @Culture);

    UPDATE [auth].[AppUser] SET [LastSignInUtc] = @Now WHERE [Email] = @Email;

    COMMIT TRANSACTION;

    SELECT f.[UserId], f.[PublicId], f.[Email], f.[DisplayName], f.[TenantId], f.[PreferredCulture], f.[Role], f.[ClientName], f.[HasPractice], f.[SessionVersion]
    FROM [auth].[AppUser] u
    CROSS APPLY [auth].[fn_SignedInUser](u.[UserId]) f
    WHERE u.[Email] = @Email;
END;
