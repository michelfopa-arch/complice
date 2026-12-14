using System.Data;
using Complice.Core.Data;
using Complice.Core.Email;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Auth;

/// <summary>
/// The user as the app sees them (auth.fn_SignedInUser). An accountant working on a client (roadmap #24) gets that
/// business as <see cref="TenantId"/> and its name as <see cref="ClientName"/>. <see cref="SessionVersion"/> goes in
/// the sign-in cookie: a cookie made before the user's sessions were ended carries an older one.
/// </summary>
public sealed record SignedInUser(
    int UserId, Guid PublicId, string Email, string? DisplayName, int? TenantId, string PreferredCulture, string Role, string? ClientName = null,
    bool HasPractice = false, int SessionVersion = SignedInUser.FirstSessionVersion)
{
    public bool IsOwner => Role == UserRoles.Owner;

    /// <summary>
    /// Whether a cookie made with <paramref name="cookieVersion"/> may stay signed in. A cookie from before session
    /// versions existed has none and counts as the first version: it keeps working (and is then given the version)
    /// until the user's sessions are ended for the first time.
    /// </summary>
    public bool AcceptsSession(int? cookieVersion) => (cookieVersion ?? FirstSessionVersion) == SessionVersion;

    /// <summary>auth.AppUser.SessionVersion of a user whose sessions were never ended.</summary>
    public const int FirstSessionVersion = 1;
}

public static class UserRoles
{
    public const string Owner = "owner";
    public const string Manager = "manager";

    /// <summary>An accountant working on a client business that has its own owner (roadmap #24): does what a manager does.</summary>
    public const string Accountant = "accountant";
}

public enum CreateCodeResult { Created, RateLimited }

/// <summary>Locked: too many wrong codes for the address in 24 hours; only the emailed link signs in.</summary>
public enum VerifyStatus { Success, Invalid, Expired, Locked }

public sealed record VerifyResult(VerifyStatus Status, SignedInUser? User = null);

/// <summary>Calls the [auth] sign-in procedures and maps their business errors (AD-3, AD-11).</summary>
public sealed class AuthData(SqlConnectionFactory connections)
{
    private const int RateLimitError = 50010;
    private const int ExpiredError = 50011;
    private const int InvalidError = 50012;
    private const int LockedError = 50013;

    /// <summary>Wrong codes allowed per email address over 24 hours before only the emailed link works.</summary>
    public const int MaxFailedCodesPerDay = 20;

    public async Task<CreateCodeResult> CreateLoginCodeAsync(
        string email, string code, string linkToken, string culture, EmailMessage message, CancellationToken cancellationToken = default, string? jurisdictionCode = null)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition("auth.LoginCode_Create", new
            {
                Email = email,
                CodeHash = LoginCodes.HashCode(email, code),
                LinkTokenHash = LoginCodes.HashLinkToken(linkToken),
                Culture = culture,
                message.Subject,
                message.HtmlBody,
                message.TextBody,
                JurisdictionCode = jurisdictionCode,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return CreateCodeResult.Created;
        }
        catch (SqlException ex) when (ex.Number == RateLimitError)
        {
            return CreateCodeResult.RateLimited;
        }
    }

    public Task<VerifyResult> VerifyCodeAsync(string email, string code, CancellationToken cancellationToken = default) =>
        VerifyAsync("auth.LoginCode_Verify", new { Email = email, CodeHash = LoginCodes.HashCode(email, code), MaxFailedPerDay = MaxFailedCodesPerDay }, cancellationToken);

    public Task<VerifyResult> VerifyLinkAsync(string linkToken, CancellationToken cancellationToken = default) =>
        VerifyAsync("auth.LoginCode_VerifyLink", new { LinkTokenHash = LoginCodes.HashLinkToken(linkToken) }, cancellationToken);

    /// <summary>
    /// Signs in with an email a provider (Google, Microsoft) has verified: the user with that email, created on first
    /// sign-in exactly as an email code does. The caller must have normalized the email (<see cref="LoginCodes.TryNormalizeEmail"/>).
    /// </summary>
    public async Task<SignedInUser> SignInVerifiedEmailAsync(string email, string culture, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<SignedInUser>(new CommandDefinition(
            "auth.AppUser_SignInVerifiedEmail", new { Email = email, Culture = culture },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Reads a user again, for example to refresh the sign-in cookie after their business changed.</summary>
    public async Task<SignedInUser?> GetUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<SignedInUser>(new CommandDefinition(
            "auth.AppUser_Get", new { UserId = userId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>
    /// Ends every session of the user (sign out, "sign out everywhere"): other browsers are signed out at their next
    /// recheck. Returns the new session version, or null when the user is gone.
    /// </summary>
    public async Task<int?> EndSessionsAsync(int userId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<int?>(new CommandDefinition(
            "auth.AppUser_EndSessions", new { UserId = userId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    private async Task<VerifyResult> VerifyAsync(string procedure, object parameters, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        try
        {
            var user = await connection.QuerySingleAsync<SignedInUser>(new CommandDefinition(
                procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new VerifyResult(VerifyStatus.Success, user);
        }
        catch (SqlException ex) when (ex.Number == InvalidError)
        {
            return new VerifyResult(VerifyStatus.Invalid);
        }
        catch (SqlException ex) when (ex.Number == ExpiredError)
        {
            return new VerifyResult(VerifyStatus.Expired);
        }
        catch (SqlException ex) when (ex.Number == LockedError)
        {
            return new VerifyResult(VerifyStatus.Locked);
        }
    }
}
