using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Email;
using Dapper;

namespace Complice.Tests;

public class LoginCodesTests
{
    [Fact]
    public void Generates_six_digit_codes()
    {
        for (var i = 0; i < 50; i++)
        {
            var code = LoginCodes.GenerateCode();
            Assert.Matches("^[0-9]{6}$", code);
        }
    }

    [Fact]
    public void Same_code_for_two_emails_gives_two_hashes() =>
        Assert.NotEqual(LoginCodes.HashCode("a@example.com", "123456"), LoginCodes.HashCode("b@example.com", "123456"));

    [Theory]
    [InlineData("  Sophie@Example.COM ", "sophie@example.com")]
    [InlineData("owner.name+test@gmail.com", "owner.name+test@gmail.com")]
    public void Normalizes_valid_emails(string input, string expected)
    {
        Assert.True(LoginCodes.TryNormalizeEmail(input, out var email));
        Assert.Equal(expected, email);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("Sophie <sophie@example.com>")]
    public void Rejects_invalid_emails(string input) => Assert.False(LoginCodes.TryNormalizeEmail(input, out _));
}

/// <summary>Sign-in procedures against the local database. Each test uses its own new email address.</summary>
public class SignInDatabaseTests : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    /// <summary>Removes this test's rows so the app never tries to send test emails.</summary>
    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DELETE FROM ops.EmailOutbox WHERE ToAddress = @Email;
            DELETE FROM auth.LoginCode WHERE Email = @Email;
            DELETE FROM auth.AppUser WHERE Email = @Email;
            """, new { Email = _email });
    }

    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly AuthData _auth = new(Connections);
    private readonly string _email = $"test-{Guid.NewGuid():N}@test.complice.local";

    private static EmailMessage Message(string to) => new(to, "Test code", "<p>test</p>", "test");

    private async Task<(string Code, string Token)> CreateAsync()
    {
        var code = LoginCodes.GenerateCode();
        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(CreateCodeResult.Created, await _auth.CreateLoginCodeAsync(_email, code, token, "fr", Message(_email)));
        return (code, token);
    }

    private static string WrongCode(string code) => code == "000000" ? "111111" : "000000";

    [Fact]
    public async Task Correct_code_signs_in_and_creates_the_user_once()
    {
        var (code, _) = await CreateAsync();

        var result = await _auth.VerifyCodeAsync(_email, code);

        Assert.Equal(VerifyStatus.Success, result.Status);
        Assert.Equal(_email, result.User!.Email);
        Assert.Equal("fr", result.User.PreferredCulture);
        Assert.Null(result.User.TenantId);

        var (second, _) = await CreateAsync();
        var again = await _auth.VerifyCodeAsync(_email, second);
        Assert.Equal(result.User.UserId, again.User!.UserId);
    }

    [Fact]
    public async Task A_code_works_only_once()
    {
        var (code, _) = await CreateAsync();
        Assert.Equal(VerifyStatus.Success, (await _auth.VerifyCodeAsync(_email, code)).Status);
        Assert.Equal(VerifyStatus.Expired, (await _auth.VerifyCodeAsync(_email, code)).Status);
    }

    [Fact]
    public async Task Five_wrong_attempts_disable_the_code()
    {
        var (code, _) = await CreateAsync();
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(VerifyStatus.Invalid, (await _auth.VerifyCodeAsync(_email, WrongCode(code))).Status);
        }
        Assert.Equal(VerifyStatus.Expired, (await _auth.VerifyCodeAsync(_email, code)).Status);
    }

    [Fact]
    public async Task Only_the_newest_code_works()
    {
        var (first, _) = await CreateAsync();
        var (second, _) = await CreateAsync();

        if (first != second)
        {
            Assert.Equal(VerifyStatus.Invalid, (await _auth.VerifyCodeAsync(_email, first)).Status);
        }
        Assert.Equal(VerifyStatus.Success, (await _auth.VerifyCodeAsync(_email, second)).Status);
    }

    [Fact]
    public async Task The_sixth_code_in_an_hour_is_refused()
    {
        for (var i = 0; i < 5; i++) await CreateAsync();

        var result = await _auth.CreateLoginCodeAsync(_email, LoginCodes.GenerateCode(), LoginCodes.GenerateLinkToken(), "en", Message(_email));

        Assert.Equal(CreateCodeResult.RateLimited, result);
    }

    /// <summary>Wrong codes made earlier today for this address, beyond the hourly limits.</summary>
    private async Task AddEarlierWrongCodesAsync(int count)
    {
        await using var connection = await Connections.OpenAsync();
        for (var left = count; left > 0; left -= 5)
        {
            await connection.ExecuteAsync("""
                INSERT INTO auth.LoginCode (Email, CodeHash, LinkTokenHash, Culture, CreatedUtc, ExpiresUtc, FailedAttempts)
                VALUES (@Email, @Hash, @Token, 'en', DATEADD(HOUR, -3, SYSUTCDATETIME()), DATEADD(MINUTE, -170, SYSUTCDATETIME()), @Failed);
                """, new { Email = _email, Hash = LoginCodes.HashCode(_email, "999999"), Token = LoginCodes.HashLinkToken(LoginCodes.GenerateLinkToken()), Failed = Math.Min(5, left) });
        }
    }

    [Fact]
    public async Task After_too_many_wrong_codes_in_a_day_only_the_link_signs_in()
    {
        await AddEarlierWrongCodesAsync(AuthData.MaxFailedCodesPerDay);
        var (code, token) = await CreateAsync();

        Assert.Equal(VerifyStatus.Locked, (await _auth.VerifyCodeAsync(_email, code)).Status);
        Assert.Equal(VerifyStatus.Locked, (await _auth.VerifyCodeAsync(_email, WrongCode(code))).Status);
        Assert.Equal(VerifyStatus.Success, (await _auth.VerifyLinkAsync(token)).Status);
    }

    [Fact]
    public async Task Wrong_codes_under_the_daily_limit_do_not_lock_the_address()
    {
        await AddEarlierWrongCodesAsync(AuthData.MaxFailedCodesPerDay - 1);
        var (code, _) = await CreateAsync();

        Assert.Equal(VerifyStatus.Success, (await _auth.VerifyCodeAsync(_email, code)).Status);
    }

    [Fact]
    public async Task Wrong_codes_older_than_a_day_do_not_count()
    {
        await AddEarlierWrongCodesAsync(AuthData.MaxFailedCodesPerDay);
        await using (var connection = await Connections.OpenAsync())
        {
            await connection.ExecuteAsync("UPDATE auth.LoginCode SET CreatedUtc = DATEADD(HOUR, -25, CreatedUtc), ExpiresUtc = DATEADD(HOUR, -25, ExpiresUtc) WHERE Email = @Email", new { Email = _email });
        }
        var (code, _) = await CreateAsync();

        Assert.Equal(VerifyStatus.Success, (await _auth.VerifyCodeAsync(_email, code)).Status);
    }

    [Fact]
    public async Task Ending_sessions_makes_older_cookies_stale()
    {
        var (code, _) = await CreateAsync();
        var user = (await _auth.VerifyCodeAsync(_email, code)).User!;
        Assert.Equal(SignedInUser.FirstSessionVersion, user.SessionVersion);
        Assert.True(user.AcceptsSession(null));   // a cookie from before session versions keeps working

        var version = await _auth.EndSessionsAsync(user.UserId);

        Assert.Equal(user.SessionVersion + 1, version);
        var now = (await _auth.GetUserAsync(user.UserId))!;
        Assert.Equal(version, now.SessionVersion);
        Assert.True(now.AcceptsSession(version));
        Assert.False(now.AcceptsSession(user.SessionVersion));
        Assert.False(now.AcceptsSession(null));
        Assert.Null(await _auth.EndSessionsAsync(int.MaxValue));
    }

    [Fact]
    public async Task The_link_signs_in_once()
    {
        var (_, token) = await CreateAsync();
        Assert.Equal(VerifyStatus.Success, (await _auth.VerifyLinkAsync(token)).Status);
        Assert.Equal(VerifyStatus.Expired, (await _auth.VerifyLinkAsync(token)).Status);
    }

    [Fact]
    public async Task The_code_is_queued_as_a_sensitive_email_and_never_stored_in_clear()
    {
        var (code, _) = await CreateAsync();

        await using var connection = await Connections.OpenAsync();
        var queued = await connection.QuerySingleAsync<(bool IsSensitive, string Status)>(
            "SELECT IsSensitive, Status FROM ops.EmailOutbox WHERE ToAddress = @Email", new { Email = _email });
        Assert.True(queued.IsSensitive);
        Assert.Equal("P", queued.Status);

        var storedHash = await connection.QuerySingleAsync<byte[]>(
            "SELECT CodeHash FROM auth.LoginCode WHERE Email = @Email", new { Email = _email });
        Assert.Equal(LoginCodes.HashCode(_email, code), storedHash);
    }
}

/// <summary>AD-34: each province has its own domain, and its emails come from it.</summary>
public class ProvinceSenderTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly string _email = $"test-{Guid.NewGuid():N}@test.complice.local";

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DELETE FROM ops.EmailOutbox WHERE ToAddress = @Email;
            DELETE FROM auth.LoginCode WHERE Email = @Email;
            """, new { Email = _email });
    }

    private static readonly EmailOptions Options = new()
    {
        FromAddress = "noreply@compliceontario.ca",
        FromAddresses = new(StringComparer.OrdinalIgnoreCase) { ["QC"] = "noreply@complicequebec.ca" },
    };

    [Theory]
    [InlineData("QC", "noreply@complicequebec.ca")]
    [InlineData("qc", "noreply@complicequebec.ca")]
    [InlineData("ON", "noreply@compliceontario.ca")]   // no Ontario entry: the default sender
    [InlineData(null, "noreply@compliceontario.ca")]   // operator emails
    public void Picks_the_sender_of_the_province(string? jurisdiction, string expected) =>
        Assert.Equal(expected, Options.FromFor(jurisdiction));

    [Fact]
    public async Task A_sign_in_code_on_the_Quebec_site_is_queued_for_Quebec()
    {
        var auth = new AuthData(Connections);
        var message = new EmailMessage(_email, "Test code", "<p>test</p>", "test");
        Assert.Equal(CreateCodeResult.Created, await auth.CreateLoginCodeAsync(
            _email, LoginCodes.GenerateCode(), LoginCodes.GenerateLinkToken(), "fr", message, jurisdictionCode: "QC"));

        await using var connection = await Connections.OpenAsync();
        Assert.Equal("QC", await connection.QuerySingleAsync<string?>(
            "SELECT TOP (1) JurisdictionCode FROM ops.EmailOutbox WHERE ToAddress = @Email ORDER BY EmailOutboxId DESC", new { Email = _email }));
    }
}
